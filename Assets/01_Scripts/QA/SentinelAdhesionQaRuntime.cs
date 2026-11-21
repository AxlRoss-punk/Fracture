using System;
using System.Linq;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using Fracture.Offline;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Solo EquivalenceArguments activa este caso. Camina y dispara por PlayerInputReader en los tres roles.</summary>
    public sealed class SentinelAdhesionQaRuntime : MonoBehaviour, IScriptedPlayerInput, IScriptedInputClock,
        IScriptedAbilityHold, ISimulationObserver
    {
        private EquivalenceArguments _config;
        private PlayerInputReader _input;
        private OfflineMagnetismComposition _offline;
        private OfflineTargetComposition _targets;
        private NetPlayer _local;
        private NetSentinel _netSentinel;
        private NetMagnetismWorld _world;
        private NetworkRunner _runner;
        private SentinelAdhesionQaProbe _probe;
        private SentinelController _sentinel;
        private MagnetismSceneConfig _scene;
        private readonly WindQaRoute _route = new WindQaRoute(new[] { new Vector2(-4, 12), new Vector2(-4, 20) });
        private ulong _fireTick = ulong.MaxValue, _lastInputTick, _lastObservedTick = ulong.MaxValue;
        private PlayerInputFrame _lastInput;
        private bool _sampled, _done, _bound, _sawAdhesion, _sawRelease;
        private ulong _observerEnd = ulong.MaxValue;
        private double _started;
        public bool UseInputTick => true;
        public bool AbilityHeld => _fireTick != ulong.MaxValue && _lastInputTick >= _fireTick && _lastInputTick < _fireTick + 3;

        internal static void Boot(EquivalenceArguments config)
        {
            var go = new GameObject("QA-ADH"); DontDestroyOnLoad(go);
            var runtime = go.AddComponent<SentinelAdhesionQaRuntime>();
            runtime._config = config; runtime._started = Time.realtimeSinceStartupAsDouble;
            SimulationInstrumentation.BootInput = runtime;
            Debug.Log("[QA-ADH] boot signo=" + config.AdhesionSign + ";input-normal;sin-escrituras-de-pose");
        }
        private void Update()
        {
            if (_done) return;
            if (Time.realtimeSinceStartupAsDouble - _started > 90)
            { Debug.LogError("[QA-ADH] SIN EVIDENCIA: timeout de montaje/recorrido/disparo"); _done = true; return; }
            if (_sentinel && _input) return;
            if (_bound) { Debug.LogError("[QA-ADH] SIN EVIDENCIA: composición retirada"); _done = true; return; }
            _scene = FindObjectsByType<MagnetismSceneConfig>()
                .FirstOrDefault(c => c.gameObject.scene.name == "N2_CampoMagnetico" && c.IsConfigured && c.SentinelAdhesionEnabled);
            if (!_scene) return;
            _input = FindObjectsByType<PlayerInputReader>()
                .FirstOrDefault(i => i.isActiveAndEnabled && i.gameObject.scene == _scene.gameObject.scene);
            if (!_input) return;
            _local = NetPlayer.All.FirstOrDefault(p => p && p.Object && p.Object.IsValid && p.HasInputAuthority && p.CampaignReady);
            if (_local)
            {
                _runner = _local.Runner; _world = NetMagnetismWorld.ForRunner(_runner);
                if (!_world) return;
                _netSentinel = NetSentinel.All.Where(s => s).Select(s => s.GetComponent<NetSentinel>())
                    .Where(s => s && s.Object && s.Object.IsValid && s.Runner == _runner).OrderBy(s => s.CatalogId).FirstOrDefault();
                if (!_netSentinel) return;
                _sentinel = _netSentinel.GetComponent<SentinelController>();
                _probe = _runner.gameObject.AddComponent<SentinelAdhesionQaProbe>(); _probe.Owner = this; _runner.AddGlobal(_probe);
            }
            else
            {
                var driver = FindAnyObjectByType<OfflineSimulationDriver>();
                if (!driver || !driver.IsCampaignReady) return;
                _offline = driver.GetComponent<OfflineMagnetismComposition>();
                _targets = FindAnyObjectByType<OfflineTargetComposition>();
                if (!_offline || !_offline.IsReady || !_targets) return;
                _sentinel = FindObjectsByType<SentinelController>()
                    .Where(s => s.isActiveAndEnabled && s.gameObject.scene == _scene.gameObject.scene).OrderBy(s => s.Id.Value).FirstOrDefault();
                if (!_sentinel) return;
                SimulationInstrumentation.Observer = this;
            }
            _input.ScriptedInput = this;
            _bound = true;
            Debug.Log("[QA-ADH] ready rol=" + Role + " centinela=" + _sentinel.Id.Value);
        }
        private string Role => !_runner ? "Offline" : _runner.IsServer ? "Host" : "Cliente";
        public PlayerInputFrame Sample(in SimulationStep step)
        {
            if (_sampled && _lastInputTick == step.Tick) return _lastInput;
            Vector2 move = Vector2.zero;
            float yaw = _input ? _input.Orientation.x : 0, pitch = 0;
            if (!_done && _sentinel && _input && _config.AdhesionSign != MagneticPolarity.None)
            {
                Vector3 position = _local ? _local.transform.position : _input.transform.position;
                Vector3 eye = _local ? position + Vector3.up * EquivalenceWorld.Read<float>(_local.GetComponent<NetAbilities>(), "_eyeHeight")
                    : _targets.CameraPivot.position;
                Vector3 aim = _sentinel.transform.position + Vector3.up - eye;
                yaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg;
                bool visible = aim.magnitude <= _scene.Data.Settings.Range - 1f
                    && (!UnityEngine.Physics.Raycast(eye, aim.normalized, out var hit, aim.magnitude,
                        _scene.RayLayers, QueryTriggerInteraction.Ignore) || hit.rigidbody == _sentinel.AdhesionBody);
                // Los proxies pueden tener detectCollisions=false. El rayo autoritativo valida siempre el disparo real.
                if (_fireTick == ulong.MaxValue)
                {
                    if (visible)
                    {
                        _fireTick = step.Tick + 50; // Cita fija; nunca disparar tarde ni enviar directamente al mundo.
                        Debug.Log("[QA-ADH] armed rol=" + Role + " inputTick=" + step.Tick + " fireTick=" + _fireTick);
                    }
                    else
                    {
                        Vector2 direction = _route.Advance(new Vector2(position.x, position.z));
                        Vector3 local = Quaternion.Euler(0, -yaw, 0) * new Vector3(direction.x, 0, direction.y);
                        move = new Vector2(local.x, local.z);
                    }
                }
            }
            bool fire = !_done && step.Tick == _fireTick;
            _lastInput = new PlayerInputFrame(move, yaw, pitch, false, false, 0, fire,
                _fireTick != ulong.MaxValue && step.Tick >= _fireTick ? 1ul : 0ul,
                AbilityKind.Magnetism, magneticPolarity: _config.AdhesionSign);
            _sampled = true; _lastInputTick = step.Tick;
            if (fire) Debug.Log("[QA-ADH] input rol=" + Role + " tick=" + step.Tick + " signo=" + _config.AdhesionSign);
            return _lastInput;
        }
        public void BeforeStep(in SimulationStep step) { }
        public void InputConsumed(in PlayerInputFrame input, in SimulationStep step, ulong player) { }
        public void AuthorityEvent(string kind, string actor, string target, string value, Vector3 position,
            string detail, int epoch, int sequence) { }
        public void AfterStep(in SimulationStep step)
        {
            if (_done || !_sentinel || _lastObservedTick == step.Tick) return;
            _lastObservedTick = step.Tick;
            var state = _world ? _world.State : _offline.State;
            var sign = _netSentinel ? _netSentinel.AdhesionSign : _sentinel.Polarity;
            var adhered = _netSentinel ? (bool)_netSentinel.Adhered : _sentinel.IsAdhered;
            ulong end = _netSentinel ? _netSentinel.AdhesionExpiresTick : _sentinel.AdhesionExpiresTick;
            var ai = _netSentinel ? (SentinelState)_netSentinel.State : _sentinel.State;
            if (adhered)
            {
                _sawAdhesion = true;
                if (_observerEnd == ulong.MaxValue) _observerEnd = end + WindSettings.SecondsToTicks(4, step.DeltaTime);
            }
            else if (_sawAdhesion) _sawRelease = true;
            Vector3 position = _runner && !_runner.IsServer ? _sentinel.transform.position : _sentinel.AdhesionBody.position;
            Quaternion rotation = _runner && !_runner.IsServer ? _sentinel.transform.rotation : _sentinel.AdhesionBody.rotation;
            Debug.Log("[QA-ADH] rol=" + Role + " tick=" + (_netSentinel ? _netSentinel.StateTick : step.Tick)
                + " observado=" + step.Tick + " estado=" + ai + " adherido=" + adhered
                + " signo=" + sign + " vence=" + end + " plazas+=" + state.Positive + " plazas-=" + state.Negative
                + " pose=" + position.ToString("F4", System.Globalization.CultureInfo.InvariantCulture)
                + " fuente_pose=" + (_runner && !_runner.IsServer ? "render" : "fisica")
                + " giro=" + rotation.ToString("F4", System.Globalization.CultureInfo.InvariantCulture));
            if ((_fireTick != ulong.MaxValue && step.Tick >= _fireTick + WindSettings.SecondsToTicks(8, step.DeltaTime))
                || (_config.AdhesionSign == MagneticPolarity.None && step.Tick >= _observerEnd))
            {
                _done = true;
                if (!_sawAdhesion || !_sawRelease) Debug.LogError("[QA-ADH] SIN EVIDENCIA: falta adhesión/liberación observada");
                Debug.Log("[QA-ADH] done rol=" + Role + " adhesion_observada=" + _sawAdhesion + " liberacion_observada=" + _sawRelease);
            }
        }
        private void OnDestroy()
        {
            if (_input && ReferenceEquals(_input.ScriptedInput, this)) _input.ScriptedInput = null;
            if (ReferenceEquals(SimulationInstrumentation.BootInput, this)) SimulationInstrumentation.BootInput = null;
            if (ReferenceEquals(SimulationInstrumentation.Observer, this)) SimulationInstrumentation.Observer = null;
            if (_runner && _probe) _runner.RemoveGlobal(_probe);
            if (_probe) Destroy(_probe);
        }
    }
}
