using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Physics;
using Fusion;
using UnityEngine;
using UnityEngine.AI;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Centinela de red (F3-06a). El host ejecuta el SentinelController del MVP (patrulla, percepción, persecución,
    /// neutralización) con los avatares como objetivos; los clientes solo reciben pose (NetworkTransform) y estado.
    /// -fracture-report registra los cambios de estado.
    /// </summary>
    [RequireComponent(typeof(SentinelController), typeof(ManipulableBody))]
    public sealed class NetSentinel : NetworkBehaviour
    {
        /// <summary>Centinelas vivos en esta instancia (el host los usa para el alcance y el olvido de objetivos).</summary>
        public static readonly List<SentinelController> All = new List<SentinelController>();

        private SentinelController _controller;
        private readonly List<Transform> _targets = new List<Transform>();
        private bool _report;
        private SentinelStatePresenter _presenter;
        [SerializeField, Tooltip("Renderers del modelo base que se ocultan solo al montar una variante de NetWorldLayout. Conservar visor e indicadores.")]
        private Renderer[] _variantHiddenRenderers = System.Array.Empty<Renderer>();
        private readonly Dictionary<Renderer, bool> _variantRendererStates = new Dictionary<Renderer, bool>();
        private GameObject _variantVisual;

        /// <summary>Estado replicado (SentinelState) para presentación en los clientes.</summary>
        [Networked] public byte State { get; set; }
        [Networked] public NetworkBool Neutralized { get; set; }
        /// <summary>Índice de plantilla + 1; se replica antes de Spawned, también al entrar tarde.</summary>
        [Networked] public int CatalogId { get; set; }
        [Networked] public MagneticPolarity AdhesionSign { get; set; }
        [Networked] public NetworkBool Adhered { get; set; }
        [Networked] public ulong AdhesionExpiresTick { get; set; }
        [Networked] public ulong StateTick { get; set; }
        [Networked] public ulong StunExpiresTick { get; set; }
        [Networked] public ulong StunImmuneUntilTick { get; set; }
        private NetMagnetismWorld _magnetism;
        private int _magneticId;

        public override void Spawned()
        {
            _controller = GetComponent<SentinelController>();
            _magneticId = checked((int)Object.Id.Raw);
            // Incluso una plantilla inválida deja al cliente sin escritores de física o navegación.
            if (!HasStateAuthority)
            {
                _controller.enabled = false;
                NavMeshAgent agent = GetComponent<NavMeshAgent>();
                if (agent != null) agent.enabled = false;
                Rigidbody body = GetComponent<Rigidbody>();
                if (body != null) { body.isKinematic = true; body.detectCollisions = false; }
            }
            NetPhysicsWorld world = NetPhysicsWorld.Instance;
            if (world != null && world.Layout != null && !world.Layout.TryApplySentinel(CatalogId - 1, _controller))
            {
                Debug.LogError("[Red] No se pudo aplicar la plantilla del Centinela " + CatalogId + ".", this);
                _controller.enabled = false;
                return;
            }
            // Spawned ya recibe la pose de Runner.Spawn, tanto con catálogo como en el banco sin layout.
            // Cada reinicio global crea otra instancia y pasa por aquí. Nunca recolocar un proxy tardío.
            if (HasStateAuthority && !_controller.InitializeNavigation(new Pose(transform.position, transform.rotation), externalPosePresentation: true))
            {
                Debug.LogError("[Red] No se pudo situar el agente del Centinela " + CatalogId + " en su NavMesh de aparición.", this);
                _controller.enabled = false;
                return;
            }
            _presenter = GetComponent<SentinelStatePresenter>();
            if (_presenter != null)
            {
                // CatalogId ya replica el perfil compartido, incluso para una entrada tardía.
                _presenter.SetKind(_controller.Data.Kind);
                _presenter.SetState((SentinelState)State);
            }
            // CatalogId selecciona la misma presentación en host, cliente y entrada tardía; no hay RPC histórico.
            if (world && world.Layout && world.Layout.TryGetSentinel(CatalogId - 1, out var entry) && entry.Visual)
            {
                _variantVisual = SentinelVisualPresentation.Create(entry.Visual, transform);
                if (_variantHiddenRenderers != null) foreach (var renderer in _variantHiddenRenderers)
                    if (renderer && !_variantRendererStates.ContainsKey(renderer))
                    { _variantRendererStates.Add(renderer, renderer.enabled); renderer.enabled = false; }
            }
            if (!HasStateAuthority) _controller.PresentAdhesion(AdhesionSign, AdhesionExpiresTick);
            All.Add(_controller);
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            if (HasStateAuthority)
            {
                // F3-08b: capa 10 y máscara 1280 no bastan; Query exige pertenecer al registro del host.
                world?.Register(GetComponent<ManipulableBody>());
                TryRegisterAdhesion();
                return;
            }
        }

        private void TryRegisterAdhesion()
        {
            if (!HasStateAuthority || _magnetism) return;
            var world = NetMagnetismWorld.ForRunner(Runner);
            if (world && world.RegisterSentinel(this)) _magnetism = world;
        }
        public override void FixedUpdateNetwork() => TryRegisterAdhesion();

        // Relevo A1 (D-017): el coordinador lo resuelve tras habilidades/movimiento y antes de los derribos.
        internal void ResolveAfterTick(in SimulationStep step)
        {
            if (!HasStateAuthority || _controller == null || !_controller.enabled) return;
            RefreshTargets();
            NetMissionWorld mission = NetMissionWorld.Instance;
            bool completed = mission != null && mission.IsHostReady && mission.Director.Snapshot.IsCompleted;
            // Relevo A3 (D-026): reenviar antes de simular; el Centinela nuevo no conoce la gracia anterior.
            foreach (NetLife life in NetLife.All)
                if (life != null) _controller.SetTargetAvailable(life.transform, life.IsTargetAvailable(step.Time, completed));
            var magnetism = NetMagnetismWorld.ForRunner(Runner);
            _controller.AdvanceGuardianEncounter(magnetism && magnetism.State.MechanismActive);
            _controller.Simulate(step);
            byte state = (byte)_controller.State;
            if (_report && state != State) Debug.Log("[Centinela " + CatalogId + "] estado " + (SentinelState)State + " → " + (SentinelState)state);
            State = state;
            Neutralized = _controller.State == SentinelState.Neutralized;
            AdhesionSign = _controller.Polarity;
            Adhered = _controller.IsAdhered;
            AdhesionExpiresTick = _controller.AdhesionExpiresTick;
            StateTick = step.Tick;
            StunExpiresTick = _controller.Stun.ExpiresTick;
            StunImmuneUntilTick = _controller.Stun.ImmuneUntilTick;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            // También si un proveedor reutiliza el prefab: no arrastrar la malla ni sus ocultaciones al actor siguiente.
            if (_variantVisual) { _variantVisual.SetActive(false); Destroy(_variantVisual); _variantVisual = null; }
            foreach (var pair in _variantRendererStates) if (pair.Key) pair.Key.enabled = pair.Value;
            _variantRendererStates.Clear();
            if (_magnetism) _magnetism.UnregisterSentinel(_magneticId);
            _magnetism = null;
            if (HasStateAuthority) NetPhysicsWorld.Instance?.Unregister(GetComponent<ManipulableBody>());
            All.Remove(_controller);
        }

        private float _nextReport;

        public override void Render()
        {
            if (_presenter != null) _presenter.SetState((SentinelState)State);
            if (!HasStateAuthority && _controller) _controller.PresentAdhesion(AdhesionSign, AdhesionExpiresTick);
            if (!HasStateAuthority && _controller)
                _controller.PresentStun(new SentinelStunSnapshot(StunExpiresTick, StunImmuneUntilTick), (ulong)Runner.Tick.Raw);
        }

        private void Update()
        {
            if (!_report || Object == null || !Object.IsValid || Time.unscaledTime < _nextReport) return;
            _nextReport = Time.unscaledTime + 1f;
            Debug.Log("[Centinela " + CatalogId + "] " + (HasStateAuthority ? "host" : "cliente") + " pos " + transform.position.ToString("F2")
                + " estado " + (SentinelState)State);
            if (!HasStateAuthority) return;
            NavMeshAgent agent = GetComponent<NavMeshAgent>();
            bool navigating = agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
            // Solo QA: distinguir avance del agente, pose interpolada y estrangulamiento del reloj de Unity.
            Debug.Log("[Navegacion " + CatalogId + "] tick=" + Runner.Tick.Raw + " frame=" + Time.frameCount
                + " unityTime=" + Time.timeAsDouble.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                + " unscaled=" + Time.unscaledTimeAsDouble.ToString("F3", System.Globalization.CultureInfo.InvariantCulture)
                + " dt=" + Time.deltaTime.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)
                + " foco=" + Application.isFocused + " cinematico=" + GetComponent<Rigidbody>().isKinematic
                + " nav=" + navigating + (navigating ? " detenido=" + agent.isStopped
                    + " speed=" + agent.speed.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                    + " velocity=" + agent.velocity.magnitude.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)
                    + " next=" + agent.nextPosition.ToString("F2") : ""));
        }

        private readonly List<Transform> _valid = new List<Transform>();

        private void RefreshTargets()
        {
            // Solo avatares vivos: una entrada destruida se descarta antes de comparar (revisión de Codex).
            _valid.Clear();
            foreach (NetPlayer player in NetPlayer.All) if (player != null) _valid.Add(player.transform);
            bool changed = _valid.Count != _targets.Count;
            for (int i = 0; i < _valid.Count && !changed; ++i) changed = _targets[i] != _valid[i];
            if (!changed) return;
            _targets.Clear();
            _targets.AddRange(_valid);
            _controller.SetTargets(_targets.ToArray());
        }
    }
}
