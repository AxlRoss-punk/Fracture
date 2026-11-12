using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Misión del MVP en la escena de red (F3-06b). Solo el host la ejecuta (MissionDirector, estabilizadores,
    /// salida); los clientes reciben el estado replicado y lo presentan en los mismos objetos de escena.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NetMissionWorld : MonoBehaviour
    {
        [SerializeField] private MissionDirector _director;
        [SerializeField] private RaycastInteractionWorld _interactionWorld;
        [SerializeField] private InteractionData _interactionData;
        private ulong _lastTick;
        private bool _hasTick;
        private Stabilizer[] _stabilizers;
        private ExitGate _exit;

        public static NetMissionWorld Instance { get; private set; }
        public MissionDirector Director => _director;
        public bool IsHostReady => _director != null && _director.IsInitialized;

        private void OnEnable() => Instance = this;
        private void OnDisable() { if (Instance == this) Instance = null; }

        /// <summary>Host: inicializa la misión una vez por escena y partida.</summary>
        public bool EnsureHostInitialized()
        {
            if (_director == null) return false;
            if (!_director.IsInitialized) _director.Initialize();
            return _director.IsInitialized;
        }

        public InteractionService CreateService(PlayerId player)
        {
            if (!EnsureHostInitialized()) return null;
            _director.RegisterPlayer(player);
            return new InteractionService(player, _interactionWorld, _interactionData);
        }

        public void EvaluatePlayer(PlayerId player, PlayerLifeState state, Vector3 center, in SimulationStep step)
        {
            if (IsHostReady) _director.EvaluatePlayer(player, state, center, step);
        }

        /// <summary>Una vez por tick, aunque varios avatares lo soliciten.</summary>
        public void EndStepOnce(in SimulationStep step)
        {
            if (!IsHostReady || (_hasTick && step.Tick <= _lastTick)) return;
            _hasTick = true;
            _lastTick = step.Tick;
            _director.EndStep(step);
        }

        public void ResetClock() => _hasTick = false;

        /// <summary>Cliente: presenta el estado replicado en los objetos de la escena.</summary>
        public void Present(ObjectiveSnapshot first, ObjectiveSnapshot second, bool exitOpen)
        {
            if (_stabilizers == null) _stabilizers = FindObjectsByType<Stabilizer>(FindObjectsSortMode.None);
            if (_exit == null) _exit = FindFirstObjectByType<ExitGate>();
            foreach (Stabilizer stabilizer in _stabilizers)
                if (stabilizer != null)
                    stabilizer.Present(stabilizer.Id == first.Id ? first : second);
            if (_exit != null) _exit.SetOpen(exitOpen);
        }

        /// <summary>Identificadores de objetivo en orden estable (para reconstruir el estado en los clientes).</summary>
        public bool TryGetObjectiveIds(out ObjectiveId first, out ObjectiveId second)
        {
            first = second = default;
            if (_stabilizers == null) _stabilizers = FindObjectsByType<Stabilizer>(FindObjectsSortMode.None);
            if (_stabilizers.Length != 2) return false;
            bool ordered = _stabilizers[0].Id.Value <= _stabilizers[1].Id.Value;
            first = ordered ? _stabilizers[0].Id : _stabilizers[1].Id;
            second = ordered ? _stabilizers[1].Id : _stabilizers[0].Id;
            return true;
        }
    }
}
