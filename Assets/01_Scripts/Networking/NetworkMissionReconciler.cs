using System;

namespace Fracture.Networking
{
    public enum MissionReconcileResult
    {
        AppliedInitial, AppliedUpdate, NoMission, InvalidSnapshot,
        WrongMission, WrongObjectives, ObsoleteRevision, InvalidTransition
    }

    /// <summary>IsInitial restaura la vista sin sonidos históricos; Previous solo existe en actualizaciones.</summary>
    public readonly struct NetworkMissionUpdate
    {
        public NetworkMissionSnapshot Previous { get; }
        public NetworkMissionSnapshot Current { get; }
        public bool IsInitial { get; }

        public NetworkMissionUpdate(NetworkMissionSnapshot previous, NetworkMissionSnapshot current, bool isInitial)
        {
            Previous = previous;
            Current = current;
            IsInitial = isInitial;
        }
    }

    /// <summary>
    /// Proyección local de estado confirmado, sin ejecutar objetivos, victoria ni reinicios.
    /// El adaptador autentica al host antes de Apply y confirma el contexto mediante BeginMission.
    /// Un paquete de estado nunca puede cambiar por sí mismo la sesión o la época esperada.
    /// Usar desde el mismo hilo que el ciclo de sesión y los consumidores de eventos.
    /// </summary>
    public sealed class NetworkMissionReconciler
    {
        private readonly ulong _firstObjectiveId, _secondObjectiveId;
        private ulong _sessionId, _missionEpoch;
        private NetworkMissionSnapshot _snapshot;

        public bool HasMission => _sessionId != 0;
        public bool HasSnapshot { get; private set; }
        /// <summary>default hasta el primer estado válido; comprobar HasSnapshot antes de presentarlo.</summary>
        public NetworkMissionSnapshot Snapshot => _snapshot;
        public event Action<NetworkMissionUpdate> SnapshotChanged;

        public NetworkMissionReconciler(ulong firstObjectiveId, ulong secondObjectiveId)
        {
            if (firstObjectiveId == 0 || secondObjectiveId == 0 || firstObjectiveId == secondObjectiveId)
                throw new ArgumentException("Se requieren dos objetivos válidos y distintos.");
            _firstObjectiveId = firstObjectiveId;
            _secondObjectiveId = secondObjectiveId;
        }

        /// <summary>
        /// Contexto confirmado por el ciclo de sesión. La repetición del contexto actual es idempotente.
        /// Uno nuevo invalida la vista anterior; el adaptador limpia su presentación mientras llega el estado.
        /// No llamar como consecuencia de un paquete de estado ni reutilizar contextos cerrados.
        /// </summary>
        public void BeginMission(ulong sessionId, ulong missionEpoch)
        {
            if (sessionId == 0) throw new ArgumentOutOfRangeException(nameof(sessionId));
            if (missionEpoch == 0) throw new ArgumentOutOfRangeException(nameof(missionEpoch));
            if (_sessionId == sessionId && _missionEpoch == missionEpoch) return;
            Clear();
            _sessionId = sessionId;
            _missionEpoch = missionEpoch;
        }

        /// <summary>Descarta estado al cerrar/perder sesión; la UI atiende también al evento del ciclo de sesión.</summary>
        public void Clear()
        {
            _sessionId = 0;
            _missionEpoch = 0;
            _snapshot = default;
            HasSnapshot = false;
        }

        /// <summary>
        /// Acepta solo estado completo del host autenticado. Los rechazos no alteran la vista ni emiten eventos.
        /// Revision cero es válida inicialmente; al agotar ulong debe renovarse el contexto, nunca envolverlo.
        /// </summary>
        public MissionReconcileResult Apply(in NetworkMissionSnapshot snapshot)
        {
            if (!HasMission) return MissionReconcileResult.NoMission;
            if (!snapshot.IsValid) return MissionReconcileResult.InvalidSnapshot;
            if (snapshot.SessionId != _sessionId || snapshot.MissionEpoch != _missionEpoch)
                return MissionReconcileResult.WrongMission;
            if (snapshot.First.ObjectiveId != _firstObjectiveId || snapshot.Second.ObjectiveId != _secondObjectiveId)
                return MissionReconcileResult.WrongObjectives;

            if (HasSnapshot)
            {
                if (snapshot.Revision <= _snapshot.Revision) return MissionReconcileResult.ObsoleteRevision;
                // D-011/D-024: activación permanente; la victoria es terminal dentro de la misma época.
                // El progreso aún no activado sí puede bajar al cancelar E; el reloj no retrocede.
                if ((_snapshot.First.IsActivated && !snapshot.First.IsActivated)
                    || (_snapshot.Second.IsActivated && !snapshot.Second.IsActivated)
                    || (_snapshot.IsCompleted && !snapshot.IsCompleted)
                    || snapshot.MissionTime < _snapshot.MissionTime)
                    return MissionReconcileResult.InvalidTransition;
            }

            bool isInitial = !HasSnapshot;
            NetworkMissionSnapshot previous = _snapshot;
            _snapshot = snapshot;
            HasSnapshot = true;
            SnapshotChanged?.Invoke(new NetworkMissionUpdate(previous, snapshot, isInitial));
            return isInitial ? MissionReconcileResult.AppliedInitial : MissionReconcileResult.AppliedUpdate;
        }
    }
}
