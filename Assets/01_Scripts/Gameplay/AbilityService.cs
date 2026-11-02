using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Gameplay
{
    /// <summary>Estado por jugador de autoridad. Solo el conductor llama Simulate dentro de su paso.</summary>
    public sealed class AbilityService
    {
        private readonly IManipulationWorld _world;
        private readonly AbilityData _data;
        private readonly PlayerId _player;
        private ulong _lastSequence;
        private bool _hasStep;
        private ulong _lastTick;
        private double _lastTime;
        private double _readyAt;
        public ulong Generation { get; private set; } = 1;
        public bool IsActive { get; private set; } = true;
        public AbilityState State => new AbilityState(_player, _data.Kind, _readyAt, Generation, IsActive);
        public event Action<ActionResult> AbilityResolved;
        public event Action<AbilityState> AbilityStateChanged;

        public AbilityService(PlayerId player, IManipulationWorld world, AbilityData data)
        {
            if (!player.IsValid || world == null || !data || !data.IsValid || data.Kind != AbilityKind.Push)
                throw new ArgumentException("El servicio requiere jugador, mundo y datos de empuje válidos.");
            _player = player;
            _world = world;
            _data = data;
        }

        /// <summary>Invalida solicitudes de la vida anterior; no borra recarga ni secuencia.</summary>
        public void SetActive(bool active)
        {
            if (IsActive == active)
                return;
            Generation = checked(Generation + 1);
            IsActive = active;
            AbilityStateChanged?.Invoke(State);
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
            if (id.Generation != Generation || id.Sequence <= _lastSequence)
                return ActionReason.DuplicateOrObsolete;
            // Registrar incluso los rechazos: un reintento tardío no se convierte en otra pulsación.
            _lastSequence = id.Sequence;
            if (!IsActive)
                return ActionReason.Downed;
            if (step.DeltaTime <= 0f || (_hasStep && (step.Tick < _lastTick || step.Time < _lastTime)))
                return ActionReason.Invalid;
            _hasStep = true;
            _lastTick = step.Tick;
            _lastTime = step.Time;
            if (!_data || !_data.IsValid || _data.Kind != AbilityKind.Push || request.Kind != AbilityKind.Push
                || !ValidVector(origin, false) || !ValidVector(forward, true)
                || !ValidVector(request.AimDirection, true))
                return ActionReason.Invalid;
            // F1 exige coincidencia con el pivote del paso. La tolerancia solo cubre redondeo;
            // F3 definirá el tratamiento del desfase del apuntado con latencia.
            if (Vector3.Dot(forward.normalized, request.AimDirection.normalized) < 0.9999f)
                return ActionReason.Invalid;
            if (step.Time < _readyAt)
                return ActionReason.Cooldown;
            var query = new TargetQuery(origin, forward, _data.Range, ManipulationCapabilities.Push);
            TargetQueryResult selection = _world.Query(query);
            if (!selection.IsValid)
                return ManipulationResult.FromQuery(selection.Reason);
            target = selection.TargetId;
            var manipulation = new ValidatedManipulation(id, target, query, selection.Point,
                _data.Impulse, _data.MaxSpeed, _data.MaxMass, step.Tick);
            ManipulationResult applied = _world.Apply(manipulation);
            if (!applied.Accepted)
                return applied.Reason;
            _readyAt = step.Time + _data.Cooldown;
            AbilityStateChanged?.Invoke(State);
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
