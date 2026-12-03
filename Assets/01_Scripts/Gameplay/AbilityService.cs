using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Gameplay
{
    /// <summary>Estado por jugador de autoridad. Solo el conductor llama Simulate dentro de su paso.</summary>
    public sealed class AbilityService
    {
        private readonly IManipulationWorld _world;
        private readonly Dictionary<AbilityKind, AbilityData> _data = new Dictionary<AbilityKind, AbilityData>();
        private readonly Dictionary<AbilityKind, double> _readyAt = new Dictionary<AbilityKind, double>();
        private readonly AbilityKind _defaultKind;
        private readonly PlayerId _player;
        private ulong _lastSequence;
        private bool _hasStep;
        private ulong _lastTick;
        private double _lastTime;
        public ulong Generation { get; private set; } = 1;
        public bool IsActive { get; private set; } = true;
        private AbilityPermissionPolicy _permissions;
        private CampaignRuntimePorts _campaign;
        public bool IsGranted(AbilityKind kind) => _campaign != null
            ? _campaign.Permissions.Allows(kind) : _permissions.Allows(kind);
        public void BindCampaign(CampaignRuntimePorts campaign)
        {
            if (ReferenceEquals(_campaign, campaign)) return;
            if (_campaign != null) _campaign.PermissionsChanged -= OnCampaignPermissions;
            _campaign = campaign;
            if (_campaign != null) _campaign.PermissionsChanged += OnCampaignPermissions;
        }
        private void OnCampaignPermissions(AbilityPermissionSnapshot permissions)
        { foreach (var kind in _data.Keys) AbilityStateChanged?.Invoke(GetState(kind)); }
        public void SetDevicePermissions(DeviceAssemblySnapshot state)
        { if (_campaign == null) SetPermissions(new AbilityPermissionPolicy(state)); }
        public void SetPermissions(AbilityPermissionPolicy state)
        {
            bool changed = false;
            foreach (var kind in _data.Keys) if (_permissions.Allows(kind) != state.Allows(kind)) { changed = true; break; }
            _permissions = state;
            if (changed) foreach (var kind in _data.Keys) AbilityStateChanged?.Invoke(GetState(kind));
        }
        // Compatibilidad con el consumidor de F1-03; UI multihabilidad usa GetState por tipo.
        public AbilityState State => GetState(_defaultKind);
        public AbilityState GetState(AbilityKind kind)
        {
            if (!_readyAt.TryGetValue(kind, out double readyAt))
                throw new ArgumentException("Habilidad no configurada.", nameof(kind));
            return new AbilityState(_player, kind, readyAt, Generation, IsActive, IsGranted(kind));
        }
        public event Action<ActionResult> AbilityResolved;
        public event Action<AbilityState> AbilityStateChanged;

        public AbilityService(PlayerId player, IManipulationWorld world, params AbilityData[] data)
        {
            if (!player.IsValid || world == null || data == null || data.Length == 0)
                throw new ArgumentException("El servicio requiere jugador, mundo y habilidades válidos.");
            _player = player;
            _world = world;
            foreach (AbilityData ability in data)
            {
                if (!ability || !ability.IsValid || _data.ContainsKey(ability.Kind))
                    throw new ArgumentException("Habilidad inválida o repetida.", nameof(data));
                _data.Add(ability.Kind, ability);
                _readyAt.Add(ability.Kind, 0);
            }
            _defaultKind = data[0].Kind;
        }

        /// <summary>Invalida solicitudes de la vida anterior; no borra recarga ni secuencia.</summary>
        public void SetActive(bool active)
        {
            if (IsActive == active)
                return;
            Generation = checked(Generation + 1);
            IsActive = active;
            foreach (AbilityKind kind in _data.Keys)
                AbilityStateChanged?.Invoke(GetState(kind));
        }

        /// <summary>Revalidación desde la pose autoritativa, nunca desde la selección visual.</summary>
        public ActionResult Simulate(in AbilityRequest request, Vector3 origin, Vector3 forward,
            in SimulationStep step)
        {
            ActionReason reason = ValidateAndApply(request, origin, forward, step, out EntityId target);
            var result = new ActionResult(request.Command, reason, target, step.Tick);
            AbilityResolved?.Invoke(result);
            return result;
        }

        private ActionReason ValidateAndApply(in AbilityRequest request, Vector3 origin, Vector3 forward,
            in SimulationStep step, out EntityId target)
        {
            target = default;
            CommandId id = request.Command;
            if (!id.IsValid || id.Player != _player)
                return ActionReason.Invalid;
            if (_campaign != null && (request.Context.Command != id
                || !_campaign.Accepts(request.Context, _player, Generation)))
                return ActionReason.DuplicateOrObsolete;
            if (id.Generation != Generation || id.Sequence <= _lastSequence)
                return ActionReason.DuplicateOrObsolete;
            // Registrar incluso los rechazos: un reintento tardío no se convierte en otra pulsación.
            _lastSequence = id.Sequence;
            if (!IsActive)
                return ActionReason.Downed;
            if (_data.ContainsKey(request.Kind) && !IsGranted(request.Kind)) return ActionReason.AbilityLocked;
            if (step.DeltaTime <= 0f || (_hasStep && (step.Tick < _lastTick || step.Time < _lastTime)))
                return ActionReason.Invalid;
            _hasStep = true;
            _lastTick = step.Tick;
            _lastTime = step.Time;
            if (!_data.TryGetValue(request.Kind, out AbilityData data)
                || !data || !data.IsValid || data.Kind != request.Kind
                || !ValidVector(origin, false) || !ValidVector(forward, true)
                || !ValidVector(request.AimDirection, true))
                return ActionReason.Invalid;
            // F1 exige coincidencia con el pivote del paso. La tolerancia solo cubre redondeo;
            // F3 definirá el tratamiento del desfase del apuntado con latencia.
            if (Vector3.Dot(forward.normalized, request.AimDirection.normalized) < 0.9999f)
                return ActionReason.Invalid;
            if (step.Time < _readyAt[request.Kind])
                return ActionReason.Cooldown;
            var query = new TargetQuery(origin, forward, data.Range, data.Capability);
            TargetQueryResult selection = _world.Query(query);
            if (!selection.IsValid)
                return ManipulationResult.FromQuery(selection.Reason);
            target = selection.TargetId;
            var manipulation = new ValidatedManipulation(id, target, query, selection.Point,
                data.Impulse, data.MaxSpeed, data.MaxMass, step.Tick, step.Time,
                data.Duration, data.GravityFactor, data.MaxRiseSpeed, data.AdditionalDamping,
                data.ReferenceMass, data.MinRiseScale);
            IActionBudget budget = _campaign?.Budget;
            ActionBudgetReservation reservation = default;
            if (budget != null && !budget.TryReserve(request.Context, request.Kind, out reservation))
                return ActionReason.InsufficientResource;
            if (budget != null && (!reservation.IsValid || !reservation.Context.Equals(request.Context)))
            { budget.Cancel(reservation); return ActionReason.Invalid; }
            bool accepted = false;
            try
            {
                ManipulationResult applied = _world.Apply(manipulation);
                if (!applied.Accepted) return applied.Reason;
                accepted = true;
                budget?.Commit(reservation);
            }
            finally
            {
                if (!accepted) budget?.Cancel(reservation);
            }
            _readyAt[request.Kind] = step.Time + data.Cooldown;
            AbilityStateChanged?.Invoke(GetState(request.Kind));
            return ActionReason.Accepted;
        }

        private static bool ValidVector(Vector3 value, bool direction)
        {
            float magnitude = value.sqrMagnitude;
            return !float.IsNaN(magnitude) && !float.IsInfinity(magnitude)
                && (!direction || magnitude >= 0.000001f);
        }
    }
}
