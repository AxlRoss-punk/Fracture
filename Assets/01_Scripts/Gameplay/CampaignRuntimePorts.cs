using System;
using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Puertos del conductor existente, sin Update, cargas, E/S ni decisiones de progresión/recuperación.</summary>
    public sealed class CampaignRuntimePorts : IAbilityPermissionSource
    {
        public CampaignFeatureProfile Profile { get; }
        public ulong RunId { get; }
        public ulong WorldEpoch { get; private set; }
        public bool AdmissionOpen { get; private set; } = true;
        public AbilityPermissionSnapshot Permissions { get; private set; }
        public event Action<AbilityPermissionSnapshot> PermissionsChanged;
        public event Action<ulong> WorldInvalidated;
        public event Action<PlayerResourceSnapshot> ResourcesChanged;
        public IActionBudget Budget { get; private set; }
        private readonly Dictionary<PlayerId, ResourceBinding> _resources = new Dictionary<PlayerId, ResourceBinding>();
        private readonly SortedDictionary<string, ICampaignRestoreParticipant> _participants
            = new SortedDictionary<string, ICampaignRestoreParticipant>(StringComparer.Ordinal);
        private IAbilityPermissionSource _permissionSource;
        private CampaignRestoreRequest _prepared;
        private bool _hasPrepared;
        private bool _restoreIncomplete;
        private bool _applyStarted, _closed;

        public CampaignRuntimePorts(CampaignFeatureProfile profile, ulong runId, ulong worldEpoch = 1)
        {
            if (profile == null || runId == 0 || worldEpoch == 0) throw new ArgumentException("Ámbito de campaña inválido.");
            Profile = profile; RunId = runId; WorldEpoch = worldEpoch;
            // B0 no activa economía. Si el asset ya la exige, no suplir el puerto ausente con energía infinita.
            Budget = new DefaultBudget(this, !profile.Uses(CampaignSystems.Energy));
        }
        public CampaignActionContext Context(CommandId command, EntityId target = default, ulong targetGeneration = 0)
            => new CampaignActionContext(RunId, WorldEpoch, command, target, targetGeneration);
        public bool Accepts(in CampaignActionContext context, PlayerId player, ulong generation,
            EntityId target = default, ulong targetGeneration = 0)
            => AdmissionOpen && context.Matches(RunId, WorldEpoch, player, generation, target, targetGeneration);
        public void BindBudget(IActionBudget budget)
        {
            if (budget == null) throw new ArgumentNullException(nameof(budget));
            if (!AdmissionOpen) throw new InvalidOperationException("No cambiar el presupuesto con la admisión cerrada.");
            if (ReferenceEquals(Budget, budget)) return;
            Budget.Invalidate(RunId, WorldEpoch); Budget = budget;
        }
        /// <summary>B2 conecta un origen por jugador; el conductor/HUD reciben eventos sin consultar escenas.</summary>
        public void BindResources(PlayerId player, IPlayerResourceSource source)
        {
            if (!AdmissionOpen || source == null || !player.IsValid || source.Resources.Player != player
                || source.Resources.Generation == 0)
                throw new ArgumentException("Origen de recursos inválido o admisión cerrada.");
            if (_resources.TryGetValue(player, out var previous))
            {
                if (ReferenceEquals(previous.Source, source)) return;
                previous.Source.ResourcesChanged -= previous.Changed;
            }
            else if (_resources.Count >= Profile.PlayerCapacity)
                throw new ArgumentException("Se excede el número de jugadores del perfil.");
            Action<PlayerResourceSnapshot> changed = state =>
            {
                if (state.Player != player || state.Generation == 0)
                    throw new ArgumentException("La fuente publicó recursos de otro jugador o sin generación.");
                ResourcesChanged?.Invoke(state);
            };
            _resources[player] = new ResourceBinding(source, changed);
            source.ResourcesChanged += changed;
            changed(source.Resources);
        }
        public bool TryGetResources(PlayerId player, out PlayerResourceSnapshot resources)
        {
            resources = _resources.TryGetValue(player, out var binding) ? binding.Source.Resources : default;
            return resources.Player == player && player.IsValid && resources.Generation != 0;
        }
        public void UnbindResources(PlayerId player, IPlayerResourceSource source)
        {
            if (!AdmissionOpen) throw new InvalidOperationException("No retirar recursos durante una restauración.");
            if (!_resources.TryGetValue(player, out var binding) || !ReferenceEquals(source, binding.Source)) return;
            source.ResourcesChanged -= binding.Changed; _resources.Remove(player);
        }
        private sealed class ResourceBinding
        {
            public IPlayerResourceSource Source { get; }
            public Action<PlayerResourceSnapshot> Changed { get; }
            public ResourceBinding(IPlayerResourceSource source, Action<PlayerResourceSnapshot> changed)
            { Source = source; Changed = changed; }
        }
        public void BindPermissions(IAbilityPermissionSource source)
        {
            if (_closed) throw new InvalidOperationException("Ámbito de campaña cerrado.");
            if (_permissionSource != null) _permissionSource.PermissionsChanged -= PublishPermissions;
            _permissionSource = source;
            if (source != null) source.PermissionsChanged += PublishPermissions;
            PublishPermissions(source?.Permissions ?? default);
        }
        private void PublishPermissions(AbilityPermissionSnapshot permissions)
        { Permissions = permissions; PermissionsChanged?.Invoke(permissions); }
        public void RegisterRestoreParticipant(ICampaignRestoreParticipant participant)
        {
            if (!AdmissionOpen || participant == null || string.IsNullOrWhiteSpace(participant.RestoreId)
                || _participants.ContainsKey(participant.RestoreId))
                throw new ArgumentException("Participante de restauración ausente, repetido o admisión cerrada.");
            _participants.Add(participant.RestoreId, participant);
        }
        public void UnregisterRestoreParticipant(ICampaignRestoreParticipant participant)
        {
            if (!AdmissionOpen) throw new InvalidOperationException("No cambiar participantes durante una restauración.");
            if (participant != null && _participants.TryGetValue(participant.RestoreId, out var current)
                && ReferenceEquals(current, participant)) _participants.Remove(participant.RestoreId);
        }
        public void InvalidateWorld(ulong epoch)
        {
            if (_closed) throw new InvalidOperationException("Ámbito de campaña cerrado.");
            if (epoch <= WorldEpoch) throw new ArgumentException("La restauración necesita una época nueva.");
            AdmissionOpen = false; _hasPrepared = false;
            Budget.Invalidate(RunId, WorldEpoch); WorldEpoch = epoch;
            WorldInvalidated?.Invoke(epoch);
        }
        public bool PrepareRestore(in CampaignRestoreRequest request, out string diagnostic)
        {
            diagnostic = "Restauración incompatible con la campaña activa.";
            var save = request.Save;
            bool retry = _restoreIncomplete && !_applyStarted && !_hasPrepared
                && request.Run.Equals(_prepared.Run) && ReferenceEquals(save, _prepared.Save);
            if (_closed || (!AdmissionOpen && !retry) || request.Run.RunId != RunId
                || request.Run.Recovery != CampaignRecoveryPhase.Restoring
                || (retry ? request.Run.WorldEpoch != WorldEpoch : request.Run.WorldEpoch <= WorldEpoch)
                || save == null || save.RunId != RunId || save.ProfileSignature != Profile.Signature
                || save.ContentVersion != Profile.ContentVersion || request.Run.LastSaveId != save.SaveId) return false;
            // Cerrar/incrementar antes de cualquier callback, incluso si la preparación falla.
            if (!retry) InvalidateWorld(request.Run.WorldEpoch);
            _restoreIncomplete = true; _prepared = request; _applyStarted = false;
            foreach (var participant in _participants.Values)
                if (!participant.PrepareRestore(request, out diagnostic)) return false;
            _prepared = request; _hasPrepared = true; diagnostic = ""; return true;
        }
        public void ApplyPreparedRestore()
        {
            if (!_hasPrepared) throw new InvalidOperationException("Restauración no preparada; admisión cerrada.");
            _hasPrepared = false; _applyStarted = true;
            foreach (var participant in _participants.Values) participant.ApplyRestore(_prepared);
            _restoreIncomplete = false;
            // Solo el conductor decide cuándo reabrir (poses/carga/vidas resueltas).
        }
        public void ResumeAfterRestore()
        {
            if (_closed || _hasPrepared || _restoreIncomplete) throw new InvalidOperationException("Falta aplicar la restauración completa.");
            AdmissionOpen = true;
        }
        public void Close()
        {
            _closed = true; AdmissionOpen = false; _hasPrepared = false; _restoreIncomplete = true; Budget.Invalidate(RunId, WorldEpoch);
            if (_permissionSource != null) _permissionSource.PermissionsChanged -= PublishPermissions;
            _permissionSource = null;
            foreach (var binding in _resources.Values) binding.Source.ResourcesChanged -= binding.Changed;
            _resources.Clear();
        }
        private sealed class DefaultBudget : IActionBudget
        {
            private readonly bool _free;
            private readonly CampaignRuntimePorts _scope;
            public DefaultBudget(CampaignRuntimePorts scope, bool free) { _scope = scope; _free = free; }
            public bool TryReserve(in CampaignActionContext context, AbilityKind ability, out ActionBudgetReservation reservation)
            {
                bool allowed = _free && ability != AbilityKind.None && Enum.IsDefined(typeof(AbilityKind), ability)
                    && _scope.Accepts(context, context.Command.Player, context.Command.Generation, context.Target, context.TargetGeneration);
                reservation = allowed ? new ActionBudgetReservation(context.Command.Sequence, context) : default;
                return reservation.IsValid;
            }
            public void Commit(in ActionBudgetReservation reservation) { }
            public void Cancel(in ActionBudgetReservation reservation) { }
            public void Invalidate(ulong runId, ulong worldEpoch) { }
        }
    }
}
