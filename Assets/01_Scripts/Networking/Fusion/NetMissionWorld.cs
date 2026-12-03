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
        /// <summary>El host reinicia el mundo (cajas, Centinela) cuando se reinicia la misión.</summary>
        public static event System.Action WorldRestartRequested;
        /// <summary>Relevo A4 (D-029): el estado de red cierra la admisión antes de restaurar el mundo.</summary>
        public event System.Action RestartStarted;
        /// <summary>Número de reinicios de esta sesión (replicado por NetMissionState).</summary>
        public uint RestartCount { get; private set; }
        public bool IsRestarting { get; private set; }
        public bool CanAcceptPlayers => IsHostReady && !IsRestarting && !_director.Snapshot.IsCompleted;
        private ulong? _restartTick;
        public MissionDirector Director => _director;
        public bool IsHostReady => _director != null && _director.IsInitialized;

        private void OnEnable() => Instance = this;
        private void OnDisable() { if (Instance == this) Instance = null; }

        /// <summary>Host: inicializa la misión una vez por escena y partida.</summary>
        /// <summary>Host: sesión nueva. Si la misión venía de una sala anterior (misma escena), se reinicia entera.</summary>
        public void PrepareNewSession(double startedAt)
        {
            if (_director == null) return;
            // Relevo A5: el tick inicial de Fusion puede ser distinto de cero.
            if (_director.IsInitialized) _director.RestartMission(startedAt); else _director.Initialize(startedAt);
            _hasTick = false;
            _restartTick = null;
            IsRestarting = false;
            RestartCount = 0;
        }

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
        public void EndStepOnce(in SimulationStep step, bool restarting = false)
        {
            if (!IsHostReady || (_hasTick && step.Tick <= _lastTick)) return;
            _hasTick = true;
            _lastTick = step.Tick;
            if (restarting) _director.CommitMilestones(step, restarting: true);
            _director.EndStep(step, commitMilestones: !restarting);
            // Relevo A4 (D-029): mantener cerrada toda la época del tick que restauró la misión.
            if (!_restartTick.HasValue || step.Tick > _restartTick.Value) IsRestarting = false;
        }

        public void ResetClock() => _hasTick = false;

        /// <summary>
        /// Host (D-028): reinicia la misión para ambos jugadores. Misión nueva (objetivos a cero, salida cerrada),
        /// jugadores al checkpoint inicial, cuerpos y Centinela restaurados. Una vez por tick.
        /// </summary>
        public void RestartMission(in SimulationStep step)
        {
            if (!IsHostReady || (_restartTick.HasValue && _restartTick.Value == step.Tick)) return;
            _restartTick = step.Tick;
            IsRestarting = true;
            RestartStarted?.Invoke();
            if (NetMissionState.Current) NetMissionState.Current.ResetDeviceForRestart();
            _director.RestartMission(step.Time); // Relevo A5: cero segundos al reiniciar, aun con ticks globales altos.
            _hasTick = false; // la sesión nueva empieza con relojes limpios
            RestartCount++;
            WorldRestartRequested?.Invoke();
            // F3-08d: quitar primero los cuerpos antiguos; ninguna pose se valida contra el mundo descartado.
            foreach (NetLife life in NetLife.All) if (life != null) life.ResetForRestart(step);
        }

        /// <summary>D-053: la salida de la misión; las barreras de <see cref="SentinelGate"/> también son
        /// ExitGate y nunca deben recibir el estado de la salida.</summary>
        private static ExitGate FindMissionExit()
        {
            var owned = FindObjectsByType<SentinelGate>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ExitGate gate in FindObjectsByType<ExitGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!gate || !gate.gameObject.activeInHierarchy) continue;
                bool isBarrier = false;
                foreach (SentinelGate barrier in owned) if (barrier && barrier.Gate == gate) { isBarrier = true; break; }
                if (!isBarrier) return gate;
            }
            return null;
        }

        /// <summary>Cliente: presenta el estado replicado en los objetos de la escena.</summary>
        public void Present(ObjectiveSnapshot first, ObjectiveSnapshot second, bool exitOpen)
        {
            if (_stabilizers == null) _stabilizers = FindObjectsByType<Stabilizer>(FindObjectsSortMode.None);
            if (_exit == null) _exit = FindMissionExit();
            foreach (Stabilizer stabilizer in _stabilizers)
                if (stabilizer != null)
                    stabilizer.Present(stabilizer.Id == first.Id ? first : second);
            if (_exit != null) _exit.SetOpen(exitOpen);
        }
        public void Present(MissionSnapshot snapshot)
        {
            if (!snapshot.UsesCollection) { Present(snapshot.First, snapshot.Second, snapshot.ExitOpen); return; }
            if (_exit == null) _exit = FindMissionExit();
            if (_exit != null) _exit.SetOpen(snapshot.ExitOpen);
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
