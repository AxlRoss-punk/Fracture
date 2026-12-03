using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Networking.FusionAdapter;
using Fracture.Offline;
using Fracture.Physics;
using Fusion;
using EntityId = Fracture.Contracts.EntityId;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.QA
{
    // Assembly-CSharp: no añade dependencias entre assemblies de producción.
    // La reflexión lee puertos privados, nunca escribe campos de juego.
    internal sealed class EquivalenceWorld : IDisposable
    {
        public OfflineSimulationDriver Offline;
        public NetPlayer Avatar;
        public PlayerInputReader Input;
        public NetworkRunner Runner => Avatar ? Avatar.Runner : null;
        // Un avatar ya retirado por la campaña conserva la referencia sin runner: no es autoridad.
        public string Role => !Avatar ? "Offline" : Runner && Runner.IsServer ? "Host" : "Cliente";
        public bool Authority => !Avatar || (Runner && Runner.IsServer);
        public bool Completed => Avatar ? (bool)NetMissionState.Current.Completed : Director.Snapshot.IsCompleted;
        public Transform Player => Avatar ? Avatar.transform : Input.transform;
        public ulong LocalId => Avatar ? (ulong)Avatar.Object.InputAuthority.PlayerId : Offline.Life.Snapshot.Player.Value;
        public MissionDirector Director;
        private readonly Action<string, string, string, string, Vector3, string> _emit;
        private readonly List<Action> _unsubscribe = new List<Action>();
        private readonly Dictionary<string, string> _states = new Dictionary<string, string>();
        private readonly Dictionary<ulong, AbilityService> _services = new Dictionary<ulong, AbilityService>();
        private readonly Dictionary<ulong, PlayerLife> _lives = new Dictionary<ulong, PlayerLife>();
        private readonly Dictionary<ulong, AbilityKind> _kinds = new Dictionary<ulong, AbilityKind>();
        private readonly Dictionary<int, int> _legs = new Dictionary<int, int>();
        private readonly Dictionary<int, EquivalenceContinuousRoute> _routes = new Dictionary<int, EquivalenceContinuousRoute>();
        private readonly HashSet<int> _c3Approaches = new HashSet<int>();
        private readonly Dictionary<int, string> _impactCheckReasons = new Dictionary<int, string>();
        private readonly Dictionary<int, int> _placements = new Dictionary<int, int>();
        private readonly Dictionary<int, double> _bVisits = new Dictionary<int, double>();
        private readonly HashSet<int> _expulsionShots = new HashSet<int>();
        private readonly HashSet<int> _impactShots = new HashSet<int>();
        private readonly HashSet<int> _impactBoxes = new HashSet<int>();
        private readonly HashSet<int> _impactRetired = new HashSet<int>();
        private readonly Dictionary<ulong, int> _impactReturns = new Dictionary<ulong, int>();
        private readonly Dictionary<EntityId, string> _ids = new Dictionary<EntityId, string>();
        private readonly Dictionary<EntityId, string> _logicalIds = new Dictionary<EntityId, string>();
        private readonly Dictionary<ManipulableBody, string> _bodyIds = new Dictionary<ManipulableBody, string>();
        private readonly Dictionary<string, Transform> _targets = new Dictionary<string, Transform>();
        private ManipulableBody[] _bodies;
        private BoxCollider[] _bodyBoxes;
        private Collider[] _staticColliders;
        private SentinelController[] _sentinels;
        private NetWorldLayout _layout;
        private Transform _pivot;
        private AbilityData _push;
        private RaycastManipulationWorld _queryWorld;
        private DeviceAssemblySceneConfig _device;
        private SentinelGate _deviceGateBypass;
        private readonly Dictionary<ulong, BoxCollider> _deviceTargets = new Dictionary<ulong, BoxCollider>();
        private bool _observed;
        private bool _networkBound;
        private NetMissionState _boundMission;
        private UnityEngine.SceneManagement.Scene _boundScene;
        private bool _retired;
        public void Retire() { RestoreDeviceGate(); _retired = true; }
        // Entrada y preparación solo se cortan tras la retirada de escena; la captura usa CanCapture completo.
        public bool Retired => _retired;
        public string BindFailure { get; private set; }
        public string BindDetail { get; private set; }
        public string BindStage { get; private set; }

        // Unity convierte una referencia destruida en false. No interpretar ese avatar como Offline.
        public bool CanCapture => !_retired && EquivalenceCaptureGuard.CanCapture(_networkBound,
            _boundScene.IsValid() && _boundScene.isLoaded && Input && Input.isActiveAndEnabled,
            Avatar && Avatar.Object && Avatar.Object.IsValid && Runner && Runner.IsRunning,
            _boundMission && _boundMission.Object && _boundMission.Object.IsValid
                && NetMissionState.Current == _boundMission,
            Director && Offline && Offline.isActiveAndEnabled);

        public EquivalenceWorld(Action<string, string, string, string, Vector3, string> emit) { _emit = emit; }
        public static T Read<T>(object target, string field) => target == null ? default
            : (T)target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(target);

        public bool Bind(bool laboratory = false, N1bSceneBank bank = null)
        {
            BindFailure = BindDetail = "";
            BindStage = "input";
            Avatar = NetPlayer.All.FirstOrDefault(p => p && p.Object && p.Object.IsValid && p.HasInputAuthority);
            Input = Object.FindFirstObjectByType<PlayerInputReader>();
            if (!Input || !Input.isActiveAndEnabled) return BindPending("input", "PlayerInputReader ausente o inactivo");
            _networkBound = Avatar;
            _boundScene = Input.gameObject.scene;
            if (Avatar)
            {
                BindStage = "network_mission";
                if (!Runner || !Runner.IsRunning) return BindPending("runner", "NetworkRunner ausente o detenido");
                if (!NetMissionState.Current || !NetMissionState.Current.Object || !NetMissionState.Current.Object.IsValid)
                    return BindPending("network_mission", "NetMissionState ausente o sin objeto válido");
                if (Runner.IsServer && (!NetMissionWorld.Instance || !NetMissionWorld.Instance.IsHostReady))
                    return BindPending("host_world", "NetMissionWorld ausente o IsHostReady=false");
                Director = Runner.IsServer ? NetMissionWorld.Instance.Director : null;
                _boundMission = NetMissionState.Current;
            }
            else
            {
                BindStage = "offline_mission";
                Offline = Object.FindFirstObjectByType<OfflineSimulationDriver>();
                if (!Offline) return BindPending("offline_driver", "OfflineSimulationDriver ausente");
                if (Offline.Life == null) return BindPending("offline_life", "OfflineSimulationDriver.Life=null");
                if (!Offline.Mission || !Offline.Mission.IsInitialized)
                    return BindPending("offline_mission", "MissionDirector ausente o sin inicializar");
                Director = Offline.Mission;
            }
            BindStage = "composition";
            var composition = Avatar ? null : Object.FindFirstObjectByType<OfflineTargetComposition>();
            if (!Avatar)
            {
                if (!composition) return BindPending("offline_targets", "OfflineTargetComposition ausente");
                _pivot = composition.CameraPivot;
                if (!_pivot) return BindPending("camera_pivot", "OfflineTargetComposition.CameraPivot ausente");
            }
            _layout = Object.FindFirstObjectByType<NetWorldLayout>(FindObjectsInactive.Include);
            if (!_layout) return BindPending("layout", "NetWorldLayout ausente");
            _push = Avatar ? Read<AbilityData>(Avatar.GetComponent<NetAbilities>(), "_push")
                : composition.Ability;
            if (!_push) return BindPending("push", "AbilityData de empuje ausente");
            BindStage = "body_catalog";
            var templates = Read<ManipulableBody[]>(_layout, "_bodyTemplates");
            var sceneBank = bank ?? N1bSceneBank.ForScene(_boundScene.name);
            int expectedBodies = sceneBank?.BodyCount ?? 5;
            if (templates == null || templates.Length != expectedBodies) throw new InvalidOperationException("Catálogo QA inesperado.");
            if (templates.Distinct().Count() != expectedBodies) throw new InvalidOperationException("Catálogo QA duplicado.");
            bool catalogLabels = bank != null && bank.Key != "N1";
            if (catalogLabels)
            {
                var template = templates[bank.TargetCatalog - 1];
                var p = bank.TemplatePosition;
                if (!template || template.name != bank.TemplateName
                    || Vector3.Distance(template.transform.position, new Vector3(p.X, p.Y, p.Z)) > .01f)
                    throw new InvalidOperationException("La caja del banco QA cambió de identidad/pose en el catálogo.");
            }
            _bodies = Avatar ? Object.FindObjectsByType<NetManipulableBody>(FindObjectsSortMode.None)
                .Where(b => b.Object && b.Object.IsValid && b.Runner == Runner).OrderBy(b => b.CatalogId)
                .Select(b => b.GetComponent<ManipulableBody>()).ToArray() : templates;
            if (_bodies.Length != expectedBodies)
                return BindPending("bodies", "expected=" + expectedBodies + ";actual=" + _bodies.Length);
            _bodyBoxes = _bodies.Select(b => b.GetComponentInChildren<BoxCollider>()).ToArray();
            _staticColliders = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Where(c => c.enabled && !c.isTrigger && !c.attachedRigidbody && !(c is CharacterController)).ToArray();
            if (Avatar && (_bodies.Select(b => b.GetComponent<NetManipulableBody>().CatalogId).Distinct().Count() != expectedBodies
                || _bodies.Any(b => b.GetComponent<NetManipulableBody>().CatalogId < 1 || b.GetComponent<NetManipulableBody>().CatalogId > expectedBodies)))
                return BindPending("body_ids", "expected=1.." + expectedBodies + ";actual="
                    + string.Join(";", _bodies.Select(b => b.GetComponent<NetManipulableBody>().CatalogId)));
            foreach (var body in _bodies)
            {
                int index = Avatar ? body.GetComponent<NetManipulableBody>().CatalogId : Array.IndexOf(templates, body) + 1;
                // N1 conserva sus nombres por zona. N2/N3 enlazan C1..Cn por el catálogo de su escena.
                string label = laboratory || catalogLabels ? "C" + index : LabelFor(index, Avatar && _layout.TryGetBody(index - 1, out var entry)
                    ? entry.Pose.position : body.transform.position);
                if (_targets.ContainsKey(label)) throw new InvalidOperationException("Etiqueta QA duplicada: " + label);
                _targets[label] = body.transform;
                _ids[body.Id] = "C" + index;
                _logicalIds[body.Id] = label;
                _bodyIds[body] = "C" + index;
            }
            BindStage = "stabilizers";
            var stabilizers = Object.FindObjectsByType<Stabilizer>(FindObjectsSortMode.None).OrderBy(s => s.Id.Value).ToArray();
            int expectedStabilizers = bank?.StabilizerCount ?? 2;
            if (stabilizers.Length != expectedStabilizers)
                return BindPending("stabilizers", "expected=" + expectedStabilizers + ";actual=" + stabilizers.Length);
            if (stabilizers.Length == 2)
            {
                _targets["A"] = stabilizers[0].transform; _targets["B"] = stabilizers[1].transform;
            }
            BindStage = "sentinels";
            _sentinels = Object.FindObjectsByType<SentinelController>(FindObjectsSortMode.None)
                .Where(s => !Avatar || (s.TryGetComponent<NetSentinel>(out var net)
                    && net.Object && net.Object.IsValid && net.Runner == Runner))
                .OrderBy(s => s.Id.Value).ToArray();
            int expectedSentinels = laboratory ? 1 : sceneBank?.SentinelCount ?? 2;
            if (_sentinels.Length != expectedSentinels)
                return BindPending("sentinels", "expected=" + expectedSentinels + ";actual=" + _sentinels.Length);
            if (Avatar && (_sentinels.Select(s => s.GetComponent<NetSentinel>().CatalogId).Distinct().Count() != expectedSentinels
                || _sentinels.Any(s => s.GetComponent<NetSentinel>().CatalogId < 1 || s.GetComponent<NetSentinel>().CatalogId > expectedSentinels)))
                return BindPending("sentinel_ids", "expected=1.." + expectedSentinels + ";actual="
                    + string.Join(";", _sentinels.Select(s => s.GetComponent<NetSentinel>().CatalogId)));
            foreach (var s in _sentinels)
            {
                var net = s.GetComponent<NetSentinel>();
                int index = net ? net.CatalogId : Array.IndexOf(_sentinels, s) + 1;
                _targets["S" + index] = s.transform; _ids[s.Id] = "S" + index;
                var manipulated = s.GetComponent<ManipulableBody>();
                if (manipulated && manipulated.Id.IsValid) _ids[manipulated.Id] = "S" + index;
                if (!Authority) continue;
                Action<SentinelStateChanged> transition = e => _emit("sentinel_transition", "", "S" + index, e.Current.ToString(),
                    s.transform.position, "previous=" + e.Previous + ";source_tick=" + e.Tick);
                s.StateChanged += transition; _unsubscribe.Add(() => { if (s) s.StateChanged -= transition; });
                Action<SentinelNeutralized> neutralized = e => _emit("neutralized_cause", "", Id(e.Sentinel), e.Cause.ToString(),
                    s.transform.position, "impactor=" + Id(e.Impactor) + ";impactor_logical=" + LogicalId(e.Impactor) + ";source_tick=" + e.Tick);
                s.Neutralized += neutralized; _unsubscribe.Add(() => { if (s) s.Neutralized -= neutralized; });
            }
            BindStage = "subscriptions";
            if (Authority)
            {
                Action<CheckpointReached> checkpoint = e => _emit("checkpoint", Actor(e.Player.Value), "", e.Checkpoint.Value.ToString(),
                    Vector3.zero, "source_tick=" + e.Tick);
                Director.CheckpointReached += checkpoint;
                _unsubscribe.Add(() => { if (Director) Director.CheckpointReached -= checkpoint; });
                Action<ObjectiveStateChanged> objective = e =>
                {
                    if (stabilizers.Length == 0) return; // N3 observa hitos, sin inventar objetivos A/B.
                    if (e.Previous.IsActivated != e.Current.IsActivated)
                        _emit("objective_confirmed", "", e.Current.Id == stabilizers[0].Id ? "A" : "B",
                            e.Current.IsActivated ? "1" : "0", Vector3.zero, "source_tick=" + e.Tick);
                };
                Action<MissionCompleted> victory = e => _emit("victory_confirmed", Actor(e.Player.Value), "", "1",
                    Vector3.zero, "source_tick=" + e.Tick);
                Director.ObjectiveStateChanged += objective; Director.MissionCompleted += victory;
                _unsubscribe.Add(() => { if (Director) { Director.ObjectiveStateChanged -= objective; Director.MissionCompleted -= victory; } });
                RaycastManipulationWorld world = Avatar ? NetPhysicsWorld.Instance.World as RaycastManipulationWorld
                    : Object.FindFirstObjectByType<RaycastManipulationWorld>();
                _queryWorld = world;
                if (world)
                {
                    Action<BodyRecovered> recovered = e => _emit("recovered", "", Id(e.EntityId), e.Reason.ToString(),
                        Vector3.zero, "source_tick=" + e.Tick);
                    world.BodyRecovered += recovered; _unsubscribe.Add(() => { if (world) world.BodyRecovered -= recovered; });
                }
            }
            BindStage = "services";
            RefreshServices();
            BindStage = "bound";
            return true;
        }

        private bool BindPending(string reason, string detail)
        {
            BindFailure = reason; BindDetail = detail;
            return false;
        }

        // Las cinco etiquetas espaciales históricas siguen iguales; las altas de D-053 usan catálogo.
        private static string LabelFor(int catalog, Vector3 position) => catalog > 5 ? "C" + catalog
            : position.z > 38 ? "C3" : position.x > 3 ? "C5"
            : position.x < -3 ? "C4" : position.z > 18 ? "C2" : "C1";
        public string Actor(ulong id) => !Avatar || (Avatar && id == (ulong)Runner.LocalPlayer.PlayerId) ? "local" : "peer";
        private string Id(EntityId id) => _ids.TryGetValue(id, out string name) ? name : "entity:" + id.Value;
        private string LogicalId(EntityId id) => _logicalIds.TryGetValue(id, out string name) ? name : Id(id);
        public void Consumed(PlayerInputFrame input, ulong id) { _kinds[id] = input.SelectedAbility; }

        // Preparación exactamente al recibir la entrada real, también para cliente operador.
        // El reloj peer independiente no decide en qué tick se expone al jugador.
        public void PrepareConsumedInput(in PlayerInputFrame input, ulong id, EquivalenceInputSequence source, bool teleport)
        {
            if (!teleport || !Authority || source == null || source.PreparingDevice || source.Finished) return;
            var leg = source.Legs[source.Index];
            int actorKey = Actor(id) == "local" ? -1 : checked((int)id);
            if (input.InteractHeld && !source.StageBlocked && (leg.Target == "B" || leg.Name == "A_despues_B")
                && !_bVisits.ContainsKey(actorKey))
            {
                double end = 0;
                for (int i = 0; i <= source.Index; ++i) end += source.Legs[i].Seconds;
                if (end - source.Time > 1.2 && VisitReady(leg, source.Scenario))
                {
                    // Entrar al consumir E, antes del motor/interacción. Un lote anticipado no gasta
                    // la visita en el refugio ni alarga la exposición a S2 mientras espera otra entrada.
                    _bVisits[actorKey] = source.Time;
                    PlacePlayer(RemotePlayer(actorKey), leg.Feet, leg.Target + "_entrada_desde_refugio");
                }
            }
            if (input.AbilityPressed && leg.Name.StartsWith("expulsar_seguro_", StringComparison.Ordinal))
                _expulsionShots.Add(actorKey);
            if (!input.AbilityPressed || input.SelectedAbility != AbilityKind.Push) return;
            if (leg.Name != "C2_impacto" || !leg.Fire || _impactShots.Contains(actorKey)) return;
            var sentinel = _targets["S1"].GetComponent<SentinelController>();
            ObserveSentinel(sentinel.transform, out var position, out var forward);
            if (source.StageBlocked || !ImpactGeometry(leg, sentinel, position, forward, sentinel.State, 0))
            {
                _emit("error", Actor(id), leg.Name, "preparacion_invalida", position,
                    "S1_o_trayectoria_cambiaron_antes_del_disparo;operador_conservado_en_refugio");
                return;
            }
            Vector3 origin = leg.Feet + Vector3.up * (Avatar ? NetSpawnSelection.AvatarCenterHeight + .6f
                : _pivot.position.y - Player.position.y);
            Vector3 direction = Quaternion.Euler(input.Pitch, input.Yaw, 0) * Vector3.forward;
            Vector3 horizontal = direction; horizontal.y = 0;
            Vector3 planned = _targets[leg.Target].GetComponentInChildren<Collider>().bounds.center - leg.Feet;
            planned.y = 0;
            var selection = _queryWorld.Query(new TargetQuery(origin, direction, _push.Range, _push.Capability));
            if (!selection.IsValid || selection.TargetId != _targets[leg.Target].GetComponent<ManipulableBody>().Id
                || Vector3.Dot(horizontal.normalized, planned.normalized) < .9999f)
            {
                _emit("error", Actor(id), leg.Name, "apuntado_invalido", origin,
                    "rayo_consumido=" + selection.Reason + ";operador_conservado_en_refugio");
                return;
            }
            _impactShots.Add(actorKey);
            _impactReturns[id] = actorKey;
            _placements[actorKey] = source.Index * 2 + 1;
            PlacePlayer(RemotePlayer(actorKey), leg.Feet, "C2_impacto_disparo");
        }

        private NetPlayer RemotePlayer(int actorKey) => Avatar && actorKey != -1
            ? NetPlayer.All.First(p => p && p.Object && p.Object.IsValid && p.Runner == Runner
                && p.Object.InputAuthority.PlayerId == actorKey) : null;

        private bool VisitReady(EquivalenceSequence.Leg leg, string scenario)
        {
            var threat = _targets["S2"];
            ObserveSentinel(threat, out var position, out _);
            var state = threat.GetComponent<SentinelController>().State;
            if (!EvasionWindow(leg, scenario, position, state)) return false;
            if (leg.Name != "A_despues_B") return true;
            ObserveSentinel(_targets["S1"], out position, out _);
            Vector3 delta = position - leg.Feet; delta.y = 0;
            return delta.magnitude >= 6.9f;
        }

        private static bool EvasionWindow(EquivalenceSequence.Leg leg, string scenario, Vector3 position, SentinelState state)
        {
            Vector3 delta = position - leg.Feet; delta.y = 0;
            return state == SentinelState.Neutralized || (delta.magnitude >= 6.9f && (scenario != "T2" || state == SentinelState.Patrol));
        }

        private void RetireImpact(ulong id)
        {
            int actorKey = _impactReturns[id];
            _impactReturns.Remove(id);
            _impactRetired.Add(actorKey);
            _placements[actorKey] = _legs[actorKey] * 2;
            PlacePlayer(RemotePlayer(actorKey), EquivalenceSequence.ImpactRefuge, "C2_impacto_retirada_autoritativa");
        }

        public void FinishConsumedShots()
        {
            // Si vida/victoria bloqueó la acción y no hubo resultado, tampoco dejar al operador expuesto.
            foreach (ulong id in _impactReturns.Keys.ToArray())
            {
                _emit("error", Actor(id), "C2_impacto", "sin_resultado", Vector3.zero,
                    "flanco_consumido_sin_resultado_autoritativo");
                RetireImpact(id);
            }
        }

        private void ObserveSentinel(Transform threat, out Vector3 position, out Vector3 forward)
        {
            position = threat.position; forward = threat.forward;
            if (!Authority) return;
            var agent = threat.GetComponent<UnityEngine.AI.NavMeshAgent>();
            position = agent && agent.isActiveAndEnabled && agent.isOnNavMesh
                ? agent.nextPosition : threat.GetComponent<Rigidbody>().position;
            if (agent && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.velocity.sqrMagnitude > .0001f)
                forward = agent.velocity.normalized;
        }

        private bool ImpactGeometry(EquivalenceSequence.Leg leg, SentinelController sentinel,
            Vector3 position, Vector3 forward, SentinelState state, float lead)
        {
            var box = _targets[leg.Target].GetComponentInChildren<Collider>().bounds;
            var target = sentinel.GetComponentInChildren<Collider>().bounds;
            float corridor = Mathf.Min(box.extents.x, box.extents.z) + Mathf.Min(target.extents.x, target.extents.z);
            var body = _targets[leg.Target].GetComponent<Rigidbody>();
            if (!_push || !_push.IsValid || body.linearVelocity.sqrMagnitude > .01f
                || _targets[leg.Target].GetComponent<ManipulableBody>().HasGravityEffect
                || box.max.y < target.min.y || box.min.y > target.max.y) return false;
            return EquivalenceSequence.ImpactGeometry(position, forward, state, box.center, leg.Feet,
                EquivalenceSequence.ImpactRefuge, sentinel.Data.DetectionRange, sentinel.Data.FieldOfViewDegrees,
                sentinel.Data.ProximityRadius, sentinel.Data.PatrolSpeed, lead, corridor,
                Mathf.Min(_push.Impulse / body.mass, _push.MaxSpeed));
        }

        public void RefreshServices()
        {
            if (!Authority) return;
            if (Avatar)
            {
                foreach (var player in NetPlayer.All)
                {
                    if (!player || !player.Object || !player.Object.IsValid || player.Runner != Runner) continue;
                    ulong id = (ulong)player.Object.InputAuthority.PlayerId;
                    Subscribe(id, Read<AbilityService>(player.GetComponent<NetAbilities>(), "_service"),
                        Read<PlayerLife>(player.GetComponent<NetLife>(), "_life"));
                }
            }
            else Subscribe(LocalId, Offline.Abilities, Offline.Life);
        }

        private void Subscribe(ulong id, AbilityService service, PlayerLife life)
        {
            if (service != null && (!_services.TryGetValue(id, out var old) || old != service))
            {
                _services[id] = service;
                Action<ActionResult> result = e =>
                {
                    _emit("ability_result", Actor(id), Id(e.Target), e.Reason.ToString(), Vector3.zero,
                        "ability=" + (_kinds.TryGetValue(id, out var kind) ? kind.ToString() : "unknown")
                        + ";logical_target=" + LogicalId(e.Target) + ";command=" + e.Command.Sequence
                        + ";generation=" + e.Command.Generation + ";source_tick=" + e.Tick);
                    // AbilityResolved ocurre después de aplicar el impulso y antes de avanzar IA/vida.
                    // Retirar por resultado de la autoridad, sin esperar reloj, snapshot ni fin de etapa.
                    if (_impactReturns.ContainsKey(id)) RetireImpact(id);
                };
                service.AbilityResolved += result; _unsubscribe.Add(() => service.AbilityResolved -= result);
            }
            if (life == null || (_lives.TryGetValue(id, out var previous) && previous == life)) return;
            _lives[id] = life;
            Action<PlayerDowned> down = e => _emit("downed_cause", Actor(id), "", e.Cause.ToString(), Vector3.zero, "source_tick=" + e.Tick);
            Action<PlayerRespawned> respawn = e => _emit("respawn_checkpoint", Actor(id), "", e.Checkpoint.Value.ToString(), Vector3.zero,
                "generation=" + e.Generation + ";source_tick=" + e.Tick);
            life.PlayerDowned += down; life.PlayerRespawned += respawn;
            _unsubscribe.Add(() => { life.PlayerDowned -= down; life.PlayerRespawned -= respawn; });
        }

        /// <summary>Solo la autoridad coloca cuerpos; el cliente nunca modifica snapshots ni física.</summary>
        public void Prepare(EquivalenceInputSequence source, in SimulationStep step, bool teleport, NetPlayer remote = null, bool place = true)
        {
            // El prólogo coloca artificialmente al recolector; E y la concesión siguen siendo reales.
            if (source.PreparingDevice)
            {
                PrepareDevice(source, step, remote, observe: place);
                if (source.PreparingDevice) return;
            }
            if (teleport && !place)
            {
                using (source.ProjectClock(step)) PrepareCurrent(source, step, teleport, remote, place);
            }
            else PrepareCurrent(source, step, teleport, remote, place);
        }

        // También lo usa N1b. No valida parkour, despeje de Caja_05 ni recorrido de D-053.
        // Solo BeforeStep de la autoridad coloca; los polls/proxies orientan entrada y esperan la foto.
        public void PrepareDevice(EquivalenceInputSequence source, in SimulationStep step, NetPlayer remote = null, bool observe = true)
        {
            source.Move = Vector2.zero;
            if (source.Failure != null) { RestoreDeviceGate(); return; }
            if (!_device) _device = DeviceAssemblySceneConfig.FindFor(_boundScene);
            if (!_device || !_device.BlockingEnabled) { source.Fail("dispositivo_sin_bloqueo_o_configuracion"); RestoreDeviceGate(); return; }
            var state = _device.Snapshot;
            var prologue = source.DevicePrologue;
            // Preparación artificial declarada: no neutraliza S3 ni acredita la resolución de B.
            // Se aplica en cada par, igual que su barrera local; no escribe snapshots ni cuerpos de red.
            if (prologue.Level == LevelId.N1 && !state.HasPiece(EquivalenceDevicePrologue.SecondPiece)
                && !BypassDeviceGate(source)) return;
            foreach (ulong id in prologue.PickupIds)
            {
                if (!_deviceTargets.ContainsKey(id))
                {
                    var pieces = Object.FindObjectsByType<DevicePiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Where(p => p.gameObject.scene == _boundScene && p.PieceId == id).ToArray();
                    if (pieces.Length != 1) { source.Fail("recogible_dispositivo_ausente_o_duplicado:" + id); RestoreDeviceGate(); return; }
                    var visual = pieces[0].transform.Find("Visual");
                    var box = visual ? visual.GetComponent<BoxCollider>() : null;
                    if (!box) { source.Fail("collider_visual_dispositivo_ausente:" + id); RestoreDeviceGate(); return; }
                    _deviceTargets.Add(id, box);
                }
            }
            Transform player = remote ? remote.transform : Player;
            string actor = remote ? "peer" : "local";
            Vector3 feet = Feet(player);
            bool arrived = prologue.Target != 0 && EquivalenceDevicePrologue.Arrived(feet,
                DeviceDestination(prologue.Target));
            if (observe)
            {
                string snapshot = state.Epoch + ":" + state.HasPiece(1001) + ":" + state.HasPiece(1002)
                    + ":" + state.IsAssembled;
                string key = "device_snapshot:" + actor;
                if (!_states.TryGetValue(key, out string previous) || previous != snapshot)
                {
                    _states[key] = snapshot;
                    _emit("device_snapshot", actor, state.Level.ToString(), snapshot, feet,
                        "blocking=1;push=" + state.Allows(AbilityKind.Push) + ";gravity=" + state.Allows(AbilityKind.Gravity)
                        + ";observation=" + (Authority ? "authority" : "replicated") + ";source_tick=" + step.Tick);
                }
                string transition = prologue.Observe(state, step, arrived);
                if (transition != null)
                    _emit("device_prologue", actor, prologue.Target.ToString(), transition, feet,
                        "device_epoch=" + state.Epoch + ";preparation_s=" + EquivalenceCsv.N(prologue.Elapsed)
                        + ";collector=" + prologue.Collector + ";preparation=teleport;validates_route=0;source_tick=" + step.Tick);
                if (prologue.Failure != null) { source.Fail(prologue.Failure); RestoreDeviceGate(); return; }
                if (Authority && prologue.TryTakePlacement(out ulong pickup))
                {
                    PlacePlayer(remote, pickup == 0 ? EquivalenceDevicePrologue.PreparationExit(remote != null)
                        : DeviceDestination(pickup), "device_prologue:" + pickup);
                }
            }
            if (prologue.Ready) { RestoreDeviceGate(); return; }
            if (prologue.Target == 0) return;
            Vector3 aim = DeviceAim(prologue.Target);
            Vector3 eye = Avatar ? player.position + Vector3.up * .6f : _pivot.position;
            Vector3 direction = aim - eye;
            source.Yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            source.Pitch = -Mathf.Atan2(direction.y,
                new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
        }

        private Vector3 DeviceAim(ulong id)
        {
            var collider = _deviceTargets[id];
            return collider.transform.TransformPoint(collider.center);
        }

        private Vector3 DeviceDestination(ulong id) => EquivalenceDevicePrologue.PreparationFeet(id,
            _deviceTargets[id].GetComponentInParent<DevicePiecePickup>().transform.position);

        private bool BypassDeviceGate(EquivalenceInputSequence source)
        {
            if (_deviceGateBypass) return true;
            var gates = Object.FindObjectsByType<SentinelGate>(FindObjectsSortMode.None)
                .Where(g => g.gameObject.scene == _boundScene && g.SentinelEntityId == 1002).ToArray();
            if (gates.Length != 1 || !gates[0].isActiveAndEnabled || !gates[0].IsConfigured)
            {
                source.Fail("barrera_dispositivo_ausente_o_sin_configurar");
                return false;
            }
            _deviceGateBypass = gates[0];
            _deviceGateBypass.enabled = false;
            _deviceGateBypass.Gate.SetOpen(true);
            _emit("device_gate_bypass", "", "S3", "begin", Vector3.zero,
                "preparation=teleport;validates_route=0;validates_neutralization=0;sentinel_entity=1002");
            return true;
        }

        private void RestoreDeviceGate()
        {
            if (!_deviceGateBypass) return;
            var gate = _deviceGateBypass;
            _deviceGateBypass = null;
            gate.enabled = true;
            gate.Refresh();
            _emit("device_gate_bypass", "", "S3", "end", Vector3.zero,
                "validates_route=0;validates_neutralization=0;restored_from_current_sentinel=1");
        }

        private void PrepareCurrent(EquivalenceInputSequence source, in SimulationStep step, bool teleport, NetPlayer remote, bool place)
        {
            double begin = source.Clock(step);
            if (source.Finished) return;
            var leg = source.Legs[source.Index];
            bool safeExpulsion = leg.Name.StartsWith("expulsar_seguro_", StringComparison.Ordinal);
            Transform player = remote ? remote.transform : Player;
            int actorKey = remote ? remote.Object.InputAuthority.PlayerId : -1;
            bool changed = !_legs.TryGetValue(actorKey, out int last) || last != source.Index;
            bool waiting = source.Scenario == "Quieto" || leg.Name.StartsWith("recuperar", StringComparison.Ordinal)
                || leg.Name.StartsWith("reaparicion", StringComparison.Ordinal) || leg.Name.StartsWith("esperar", StringComparison.Ordinal)
                || leg.Name.StartsWith("soltar", StringComparison.Ordinal) || leg.Name.StartsWith("R_", StringComparison.Ordinal)
                || leg.Name == "ventana_completa" || leg.Name == "acciones_tras_victoria";
            // Los polls pueden anticipar varios ticks. Los hitos y las visitas pertenecen al paso simulado.
            if (changed && (place || !teleport))
            {
                _legs[actorKey] = source.Index;
                _bVisits.Remove(actorKey);
                _expulsionShots.Remove(actorKey);
                _impactShots.Remove(actorKey);
                _impactBoxes.Remove(actorKey);
                _impactRetired.Remove(actorKey);
                _impactCheckReasons.Remove(actorKey);
                _emit("stage", remote ? "peer" : "local", leg.Name, source.Index.ToString(), player.position,
                    source.Scenario + ";logical_t=" + EquivalenceCsv.N(source.Time) + ";elapsed_s=" + EquivalenceCsv.N(source.ElapsedTime)
                    + ";source_tick=" + step.Tick);
                if (Authority)
                    _emit("qa_clock", remote ? "peer" : "local", leg.Name, source.Index.ToString(), player.position,
                        "logical_t=" + EquivalenceCsv.N(source.Time) + ";elapsed_s=" + EquivalenceCsv.N(source.ElapsedTime)
                        + ";source_dt=" + EquivalenceCsv.N(step.DeltaTime) + ";source_tick=" + step.Tick);
            }
            if (!teleport && source.Continuous)
            {
                PrepareContinuous(source, step, leg, player, actorKey, remote ? "peer" : "local");
                return;
            }
            if (place && teleport && Authority && leg.Name == "C2_impacto" && leg.Fire && _impactBoxes.Add(actorKey))
            {
                var box = _targets[leg.Target];
                var body = box.GetComponent<Rigidbody>();
                Vector3 center = EquivalenceSequence.ImpactBoxCenter;
                center.y = box.GetComponentInChildren<Collider>().bounds.extents.y;
                body.position = center; box.position = center;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                UnityEngine.Physics.SyncTransforms();
                _emit("qa_body_place", remote ? "peer" : "local", Id(box.GetComponent<ManipulableBody>().Id), "1", center,
                    "logical_target=" + leg.Target + ";corredor_lateral_impacto;sin_fuerza_inyectada");
            }
            bool evasion = EquivalenceSequence.NeedsEvasionWindow(leg.Name);
            bool z1Window = teleport && EquivalenceSequence.NeedsZ1Window(source.Scenario, leg.Name);
            bool sentinelWindow = (leg.Name != "C2_impacto" || leg.Fire)
                && (EquivalenceSequence.NeedsSentinelWindow(leg.Name) || leg.Target == "B" || evasion || z1Window);
            if (sentinelWindow && (place || !teleport))
            {
                string threatId = z1Window ? "S3" : leg.Target == "B" || evasion ? "S2" : "S1";
                Transform threat = _targets[threatId];
                var sentinel = threat.GetComponent<SentinelController>();
                var net = threat.GetComponent<NetSentinel>();
                if (net && (!net.Object || !net.Object.IsValid)) { source.Move = Vector2.zero; return; }
                // El host consulta al controlador vivo: State replicado se publica después de simular.
                SentinelState state = Authority || !net ? sentinel.State : (SentinelState)net.State;
                ObserveSentinel(threat, out var observedPosition, out var observedForward);
                Vector3 velocity = z1Window ? ContinuousVelocity(threat, observedForward, state) : Vector3.zero;
                bool ready = z1Window ? (leg.Name == "C1"
                    ? EquivalenceSequence.FirstBoxWindow(observedPosition, observedForward, velocity, state)
                    : EquivalenceSequence.Z1Window(observedPosition, observedForward, velocity, state))
                    : leg.Target == "B" || evasion ? EvasionWindow(leg, source.Scenario, observedPosition, state)
                    : EquivalenceSequence.SentinelWindow(leg.Name, observedPosition, observedForward, state);
                if (leg.Name == "C2_impacto")
                    ready &= ImpactGeometry(leg, sentinel, observedPosition, observedForward, state, (float)leg.FireAt);
                // La espera a la IA no debe decidir si el tiro usa gravedad alterada o normal.
                // Esperar la restauración natural; no se escribe GravityState ni se llama RestoreGravity.
                bool expulsionGravityActive = false;
                if (safeExpulsion && leg.Ability == AbilityKind.Push && _targets.TryGetValue(leg.Target, out var expulsionBox))
                {
                    var gravity = expulsionBox.GetComponent<NetGravityState>();
                    expulsionGravityActive = Authority || !gravity ? expulsionBox.GetComponent<ManipulableBody>().HasGravityEffect
                        : gravity.GravityState.IsActive;
                    ready &= !expulsionGravityActive;
                }
                if (leg.Name == "A_despues_B")
                {
                    var s1 = _targets["S1"].GetComponent<SentinelController>();
                    var agent = s1.GetComponent<UnityEngine.AI.NavMeshAgent>();
                    Vector3 position = Authority && agent && agent.isActiveAndEnabled && agent.isOnNavMesh
                        ? agent.nextPosition : s1.transform.position;
                    Vector3 distance = position - leg.Feet; distance.y = 0;
                    ready &= distance.magnitude >= 6.9f;
                }
                string transition = source.ObserveSentinelWindow(step, ready, z1Window ? EquivalenceSequence.Z1WaitLimit
                    : leg.Target == "B" || evasion ? 21 : EquivalenceSequence.SentinelWaitLimit);
                if (z1Window && transition == "timeout") source.Fail("timeout_ventana_Z1:" + leg.Name);
                if (transition != null)
                    _emit(Authority ? "stage_wait" : "stage_wait_snapshot", remote ? "peer" : "local", leg.Name, transition,
                        observedPosition, "sentinel=" + threatId + ";state=" + state
                        + ";forward=" + Vector(observedForward) + ";wait_s=" + EquivalenceCsv.N(source.WaitElapsed)
                        + ";logical_t=" + EquivalenceCsv.N(source.Time) + ";source_tick=" + step.Tick
                          + (leg.Name == "C2_impacto" ? ";box=" + Vector(_targets[leg.Target].GetComponent<Rigidbody>().position)
                              + ";operator=" + Vector(leg.Feet) + ";refuge=" + Vector(EquivalenceSequence.ImpactRefuge)
                              + ";geometry_ready=" + (ready ? "1" : "0") : "")
                        + (safeExpulsion ? ";body_gravity_active=" + (expulsionGravityActive ? "1" : "0") : "")
                        + (z1Window ? ";velocity=" + Vector(velocity) + ";preparation=teleport;validates_neutralization=0" : ""));
            }
            // Esperar fuera de la exposición al Centinela. El timeout conserva el refugio y suprime acciones.
            bool impactHeld = teleport && leg.Name == "C2_impacto" && leg.Fire
                && (!_impactShots.Contains(actorKey) || _impactRetired.Contains(actorKey));
            Vector3 destination = impactHeld ? EquivalenceSequence.ImpactRefuge : source.StageBlocked ? (safeExpulsion || z1Window ? new Vector3(-2, 0, 3)
                : leg.Name == "captura" || leg.Target == "B" || evasion
                    ? new Vector3(-10.5f, 1, 40.5f) : new Vector3(-8.5f, 0, 22)) : leg.Feet;
            int placement = source.Index * 2 + (source.StageBlocked || impactHeld ? 0 : 1);
            // OnInput solo prepara intención. BeforeStep y el flanco consumido colocan en la autoridad.
            if (place && teleport && Authority && !waiting
                && (!_placements.TryGetValue(actorKey, out int placed) || placed != placement))
                {
                    _placements[actorKey] = placement;
                    PlacePlayer(remote, leg.Target == "B" || leg.Name == "A_despues_B" ? new Vector3(-10.5f, 1, 40.5f) : destination, leg.Name);
                    if (!source.StageBlocked && leg.Name.StartsWith("expulsar", StringComparison.Ordinal) && _targets.TryGetValue(leg.Target, out var box))
                    {
                        var body = box.GetComponent<Rigidbody>();
                        bool safeBank = safeExpulsion;
                        // Gravedad: ambos sobre la franja x=10..12, tiro al norte y 2 m de separación.
                        // Push: caja en el borde, tiro al oeste. Sin fuerza ni recuperación directa.
                        body.position = safeBank ? EquivalenceSequence.SafeExpulsionCenter(leg.Ability,
                                box.GetComponentInChildren<Collider>().bounds.extents.y)
                            : new Vector3(5.1f, body.mass > 50 ? 1 : .7f, 29);
                        box.position = body.position; body.linearVelocity = body.angularVelocity = Vector3.zero;
                        UnityEngine.Physics.SyncTransforms();
                        _emit("qa_body_place", remote ? "peer" : "local", leg.Target, "1", body.position,
                            (safeBank ? leg.Ability == AbilityKind.Gravity ? "suelo_este_antes_gravedad" : "borde_este_foso_gravedad_normal" : "junto_al_foso") + ";sin_fuerza_inyectada");
                    }
                    if (!source.StageBlocked && leg.Name == "S_empuje_vacio")
                    {
                        // Recolocar solo al operador, nunca a S1. Apuntar al centro del foso
                        // impide que el avance previo de patrulla convierta el tiro en diagonal al sur.
                        Vector3 sentinelPosition = _targets["S1"].GetComponent<Rigidbody>().position;
                        PlacePlayer(remote, EquivalenceSequence.PitFiringFeet(sentinelPosition), "S_empuje_al_centro_foso");
                    }
                    else if (source.Scenario == "T12b" && _targets.TryGetValue(leg.Target, out var loadBox))
                    {
                        var body = loadBox.GetComponent<Rigidbody>();
                        body.position = new Vector3(0, .55f, 12); loadBox.position = body.position;
                        body.linearVelocity = body.angularVelocity = Vector3.zero;
                        UnityEngine.Physics.SyncTransforms();
                        _emit("qa_body_place", remote ? "peer" : "local", leg.Target, "1", body.position,
                            "carga_sintetica;sin_restaurar_gravedad_ni_inyectar_fuerza");
                    }
                }
            if (place && teleport && Authority && safeExpulsion && !source.StageBlocked
                && source.Time - begin >= .6 && _expulsionShots.Contains(actorKey) && !_bVisits.ContainsKey(actorKey))
            {
                _bVisits[actorKey] = double.PositiveInfinity;
                PlacePlayer(remote, new Vector3(-2, 0, 3), leg.Name + "_retirada_al_refugio");
            }
            if (place && teleport && Authority && (leg.Target == "B" || leg.Name == "A_despues_B") && !source.StageBlocked)
            {
                // Esperar en CP1 protegido por Z3_Paso_A (z=44.5), entrar solo con separación
                // suficiente para E=1 s y salir antes de que S2 llegue. Ventana acotada: si no
                // aparece oportunidad, B queda sin evidencia; no se cambia ni congela la IA.
                if (_bVisits.TryGetValue(actorKey, out double entered)
                    && source.Time - entered >= 1.25 && !double.IsPositiveInfinity(entered))
                {
                    _bVisits[actorKey] = double.PositiveInfinity;
                    PlacePlayer(remote, new Vector3(-10.5f, 1, 40.5f), leg.Target + "_retirada_al_refugio");
                }
            }
            // Tras una preparación no se avanza al foso ni se cancela una reaparición natural.
            Vector3 feet = Avatar ? player.position - Vector3.up * NetSpawnSelection.AvatarCenterHeight : player.position;
            Vector3 delta = destination - feet; delta.y = 0;
            bool walking = !waiting && !teleport && delta.magnitude > .3f;
            source.Move = walking ? Vector2.up : Vector2.zero;
            Vector3 eye = Avatar ? player.position + Vector3.up * .6f : _pivot.position;
            // Apuntar desde la pose de tiro prevista mientras se espera en el refugio.
            // La autoridad la aplica al consumir el flanco, antes del motor y del raycast normales.
            if (impactHeld) eye += leg.Feet - feet;
            bool pendingPlacement = teleport && !place && !source.StageBlocked
                && (!_placements.TryGetValue(actorKey, out int currentPlacement) || currentPlacement != placement);
            bool pendingVisit = teleport && !place && !source.StageBlocked
                && (leg.Target == "B" || leg.Name == "A_despues_B") && !_bVisits.ContainsKey(actorKey);
            // En un lote el poll del disparo puede preceder incluso a la colocación del operador/caja.
            // Proyectar solo el apuntado del montaje ya definido; las poses se escriben en BeforeStep.
            if ((pendingPlacement || pendingVisit) && !waiting && !impactHeld)
                eye += (leg.Name == "S_empuje_vacio"
                    ? EquivalenceSequence.PitFiringFeet(_targets["S1"].GetComponent<Rigidbody>().position) : leg.Feet) - feet;
            Vector3 direction = walking ? delta : player.forward;
            if (!walking && _targets.TryGetValue(leg.Target, out var target) && target)
            {
                Collider collider = target.GetComponentInChildren<Collider>();
                Vector3 aim = collider ? collider.bounds.center : target.position;
                if (collider && leg.Target == "C1") aim = EquivalenceContinuousRoute.AimPoint("C1", collider.bounds);
                if (pendingPlacement && safeExpulsion)
                    aim = EquivalenceSequence.SafeExpulsionCenter(leg.Ability, collider.bounds.extents.y);
                else if (teleport && !place && leg.Name == "C2_impacto" && !_impactBoxes.Contains(actorKey))
                { aim = EquivalenceSequence.ImpactBoxCenter; aim.y = collider.bounds.extents.y; }
                direction = aim - eye;
            }
            if (direction.sqrMagnitude > .0001f)
            {
                source.Yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                source.Pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            }
        }

        private void PrepareContinuous(EquivalenceInputSequence source, in SimulationStep step,
            EquivalenceSequence.Leg leg, Transform player, int actorKey, string actor)
        {
            source.AllowC3Approach(false);
            if (source.Failure != null) { source.Move = Vector2.zero; return; }
            if (!_routes.TryGetValue(actorKey, out var route))
                _routes[actorKey] = route = new EquivalenceContinuousRoute();
            Vector3 feet = Feet(player);
            if (EquivalenceContinuousRoute.S2Detected(ContinuousState("S2")))
            { source.Fail("detectado_en_ruta:S2:" + leg.Name); return; }
            if (leg.Name == "C1" && !source.Departed)
            {
                var threat = _targets["S3"];
                ObserveSentinel(threat, out var position, out var forward);
                var state = ContinuousState("S3");
                var velocity = ContinuousVelocity(threat, forward, state);
                bool ready = EquivalenceContinuousRoute.C1DepartureWindow(position, forward, velocity, state);
                string departure = source.ObserveDeparture(step, ready, EquivalenceContinuousRoute.C1DepartureLimit);
                if (departure != null)
                    _emit("route_departure", actor, leg.Name, departure, position,
                        "phase=sincronizar_S3;state=" + state + ";forward=" + Vector(forward)
                        + ";velocity=" + Vector(velocity) + ";wait_s=" + EquivalenceCsv.N(source.WaitElapsed)
                        + ";logical_t=" + EquivalenceCsv.N(source.Time) + ";source_tick=" + step.Tick
                        + ";validates_neutralization=0");
                if (!source.Departed) { source.Move = Vector2.zero; source.RouteJump = false; return; }
            }
            if (leg.Name == "C2_impacto" && source.Outcome.Stage != leg.Name)
            {
                var threat = _targets["S1"];
                ObserveSentinel(threat, out var position, out var forward);
                var state = ContinuousState("S1");
                if (EquivalenceContinuousRoute.ImpactUnavailable(position, ContinuousVelocity(threat, forward, state), state,
                    feet, threat.GetComponent<SentinelController>().Data.CatchDistance, (float)source.ShotDelay, step.DeltaTime))
                {
                    ContinuousImpactReady(leg, feet, player, (float)source.ShotDelay, actorKey, actor, step, "unavailable");
                    source.Fail("impacto_no_disponible:" + leg.Name);
                    return;
                }
            }
            if (leg.Name == "C2_impacto" && !source.Departed)
            {
                ObserveSentinel(_targets["S1"], out var position, out var forward);
                string departure = source.ObserveDeparture(step,
                    EquivalenceContinuousRoute.DepartureWindow(position, forward, ContinuousState("S1")));
                if (departure != null)
                    _emit("route_departure", actor, leg.Name, departure, position,
                        "wait_s=" + EquivalenceCsv.N(source.WaitElapsed) + ";logical_t=" + EquivalenceCsv.N(source.Time)
                        + ";source_tick=" + step.Tick);
                if (!source.Departed) { source.Move = Vector2.zero; return; }
            }
            if (leg.Name == "B" && !source.Departed)
            {
                var threat = _targets["S2"];
                ObserveSentinel(threat, out var position, out var forward);
                var state = ContinuousState("S2");
                // El proxy aporta la pose observada. No consultar una fase por reloj ni mover la IA.
                bool ready = EquivalenceContinuousRoute.S2CrossingWindow(position,
                    ContinuousVelocity(threat, forward, state), state);
                string crossing = source.ObserveDeparture(step, ready, 21);
                if (crossing != null)
                    _emit("route_wait", actor, leg.Name, crossing, feet,
                        "phase=cruce_S2;sentinel=" + Vector(position) + ";state=" + state
                        + ";forward=" + Vector(forward) + ";wait_s=" + EquivalenceCsv.N(source.WaitElapsed)
                        + ";logical_t=" + EquivalenceCsv.N(source.Time) + ";source_tick=" + step.Tick);
                if (!source.Departed) { source.Move = Vector2.zero; return; }
            }
            bool arrived = route.Observe(source.Index, leg.Name, feet, step);
            bool prerequisite = leg.Name != "rodeo_Z2" || ContinuousState("S1") == SentinelState.Neutralized;
            // No salir al encuentro de un S3 vivo si el empuje de C1 ha fallado.
            // La neutralización debe proceder del contacto real, nunca de la preparación.
            prerequisite &= leg.Name != "rodeo_Z1" || ContinuousState("S3") == SentinelState.Neutralized;
            prerequisite &= leg.Name != "rodeo_Z3" || (source.Outcome.ClearanceConfirmed
                && EquivalenceContinuousRoute.C3Cleared(EquivalenceShotGeometry.BoxBounds(
                    _targets["C3"].GetComponentInChildren<BoxCollider>())));
            prerequisite &= leg.Name != "CP1" || (Avatar ? (bool)NetMissionState.Current.FirstActivated : Director.Snapshot.First.IsActivated);
            prerequisite &= leg.Name != "salida" || (Avatar ? (bool)NetMissionState.Current.SecondActivated : Director.Snapshot.Second.IsActivated);
            bool completed = Completed;
            string transition = source.ObserveArrival(step, completed || (arrived && prerequisite));
            if (transition != null)
                _emit("route_wait", actor, leg.Name, transition, feet,
                    "waypoint=" + route.Waypoint + ";destination=" + Vector(route.Destination)
                    + ";prerequisite=" + (prerequisite ? "1" : "0") + ";wait_s=" + EquivalenceCsv.N(source.WaitElapsed)
                    + ";logical_t=" + EquivalenceCsv.N(source.Time) + ";source_tick=" + step.Tick);
            if (source.Failure != null) return;
            bool c3Pending = leg.Name == "C3" && source.Outcome.Stage != "C3";
            bool c3Walking = false;
            if (!source.Navigating && (leg.Name == "C2_impacto" || c3Pending))
            {
                string aimDetail = "";
                bool blocked = false;
                bool ready = leg.Name == "C3" ? ContinuousClearanceReady(player, out aimDetail, out blocked)
                    : ContinuousImpactReady(leg, feet, player, (float)source.ShotDelay, actorKey, actor, step);
                if (c3Pending)
                {
                    ObserveSentinel(_targets["S2"], out var s2Position, out _);
                    bool corridorFree = EquivalenceContinuousRoute.S2OutsideC3Corridor(s2Position);
                    ready &= corridorFree;
                    aimDetail += ";s2_x=" + EquivalenceCsv.N(s2Position.x) + ";s2_z=" + EquivalenceCsv.N(s2Position.z)
                        + ";s2_corredor_libre=" + (corridorFree ? "1" : "0");
                }
                if (c3Pending && blocked) _c3Approaches.Add(actorKey);
                c3Walking = c3Pending && _c3Approaches.Contains(actorKey)
                    && EquivalenceContinuousRoute.Horizontal(EquivalenceContinuousRoute.C3Approach - feet) > .04f;
                transition = leg.Name == "C3" ? source.ObserveC3Aim(step, ready && !c3Walking)
                    : source.ObserveSentinelWindow(step, ready);
                if (transition != null)
                {
                    _emit(leg.Name == "C3" ? "route_window" : Authority ? "stage_wait" : "stage_wait_snapshot",
                        actor, leg.Name, transition, feet, "wait_s=" + EquivalenceCsv.N(source.WaitElapsed)
                        + ";logical_t=" + EquivalenceCsv.N(source.Time) + ";source_tick=" + step.Tick + aimDetail
                        + (c3Pending ? ";espera_s=" + EquivalenceCsv.N(source.WaitElapsed) : ""));
                    if (transition == "timeout") source.Fail("timeout_tiro_continuo:" + leg.Name);
                }
            }
            // Durante la llegada se permite caminar, pero Sample suprime acciones. Tras llegar,
            // el movimiento local se expresa respecto a la orientación de apuntado, sin dejar deriva.
            Vector3 eye = Avatar ? player.position + Vector3.up * .6f : _pivot.position;
            Vector3 destination = c3Walking ? EquivalenceContinuousRoute.C3Approach : route.Destination;
            Vector3 direction = destination - feet; direction.y = 0;
            bool walking = (source.Navigating || c3Walking) && prerequisite && !completed && source.Failure == null;
            if (!walking && _targets.TryGetValue(leg.Target, out var target) && target)
                direction = EquivalenceContinuousRoute.AimPoint(leg.Name,
                    EquivalenceShotGeometry.ObservedBounds(target.GetComponentInChildren<Collider>()), eye) - eye;
            if (direction.sqrMagnitude > .0001f)
            {
                source.Yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                source.Pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            }
            source.Move = walking ? EquivalenceContinuousRoute.Steering(feet, destination) : Vector2.zero;
            source.RouteJump = walking && route.Jump;
            source.AllowC3Approach(c3Walking);
        }

        private SentinelState ContinuousState(string id)
        {
            var target = _targets[id];
            var net = target.GetComponent<NetSentinel>();
            return Authority || !net ? target.GetComponent<SentinelController>().State : (SentinelState)net.State;
        }

        private bool ContinuousClearanceReady(Transform player, out string detail, out bool blocked)
        {
            detail = ";aim_reason=push_data";
            blocked = false;
            if (!_push || !_push.IsValid) return false;
            var collider = _targets["C3"].GetComponentInChildren<BoxCollider>();
            Vector3 eye = Avatar ? player.position + Vector3.up * .6f : _pivot.position;
            Vector3 aim = EquivalenceContinuousRoute.AimPoint("C3", EquivalenceShotGeometry.BoxBounds(collider), eye);
            // Consultar la dirección reconstruida igual que NetAbilities, también tras normalizar
            // yaw. No conceder permiso por un rayo ideal distinto del que codifica la entrada.
            Vector3 delta = aim - eye;
            float yaw = Mathf.Repeat(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg, 360);
            float pitch = -Mathf.Atan2(delta.y, new Vector2(delta.x, delta.z).magnitude) * Mathf.Rad2Deg;
            Vector3 realAim = eye + Quaternion.Euler(pitch, yaw, 0) * Vector3.forward;
            bool visible = EquivalenceShotGeometry.Visible(eye, _push.Range, collider, _bodyBoxes, realAim);
            EntityId expected = collider.attachedRigidbody.GetComponent<ManipulableBody>().Id;
            EntityId hit = visible && !Authority ? expected : default;
            if (Authority && _queryWorld)
            {
                var selection = _queryWorld.Query(new TargetQuery(eye, realAim - eye, _push.Range, _push.Capability));
                if (selection.IsValid) hit = selection.TargetId;
            }
            bool settled = collider.attachedRigidbody.linearVelocity.sqrMagnitude <= .01f
                && collider.attachedRigidbody.angularVelocity.sqrMagnitude <= .01f;
            blocked = EquivalenceContinuousRoute.C3NeedsApproach(expected, hit, visible, Authority);
            detail = ";aim_target=" + Id(hit) + ";aim_logical=" + LogicalId(hit)
                + ";aim_observation=" + (Authority ? "raycast" : "proxy_s2_only")
                + ";visible=" + (visible ? "1" : "0") + ";settled=" + (settled ? "1" : "0")
                + ";eye=" + Vector(eye) + ";ray=" + Vector(realAim - eye);
            return EquivalenceContinuousRoute.C3AimReady(expected, hit, visible, settled, Authority);
        }

        private bool ContinuousRayReaches(BoxCollider collider, Vector3 eye, Vector3 aim)
        {
            if (!_queryWorld) return false;
            var selection = _queryWorld.Query(new TargetQuery(eye, aim - eye, _push.Range, _push.Capability));
            return selection.IsValid && selection.TargetId == collider.attachedRigidbody.GetComponent<ManipulableBody>().Id;
        }

        private Vector3 ContinuousVelocity(Transform threat, Vector3 forward, SentinelState state)
        {
            var agent = threat.GetComponent<UnityEngine.AI.NavMeshAgent>();
            var data = threat.GetComponent<SentinelController>().Data;
            return Authority && agent && agent.isActiveAndEnabled && agent.isOnNavMesh
                ? agent.velocity : forward * (state == SentinelState.Chase ? data.ChaseSpeed : data.PatrolSpeed);
        }

        private bool ContinuousImpactReady(EquivalenceSequence.Leg leg, Vector3 feet, Transform player, float lead,
            int actorKey, string actor, in SimulationStep step, string failure = null)
        {
            Transform threat = _targets["S1"];
            ObserveSentinel(threat, out var position, out var forward);
            SentinelState state = ContinuousState("S1");
            var target = _targets[leg.Target];
            var boxCollider = target.GetComponentInChildren<BoxCollider>();
            var box = EquivalenceShotGeometry.BoxBounds(boxCollider);
            var body = target.GetComponent<Rigidbody>();
            var obstacle = EquivalenceShotGeometry.ObservedBounds(threat.GetComponentInChildren<Collider>());
            Vector3 velocity = ContinuousVelocity(threat, forward, state);
            float corridor = Mathf.Min(box.extents.x, box.extents.z) + Mathf.Min(obstacle.extents.x, obstacle.extents.z);
            Vector3 eye = Avatar ? player.position + Vector3.up * .6f : _pivot.position;
            bool pushValid = _push && _push.IsValid;
            float speed = pushValid ? Mathf.Min(_push.Impulse / body.mass, _push.MaxSpeed) : 0;
            // Las cajas proxy tienen detectCollisions=false: observar su OBB sin activarlas.
            // Muros y otras cajas siguen ocluyendo; la habilidad real se valida siempre en el host.
            Vector3 aim = EquivalenceContinuousRoute.AimPoint(leg.Name, box);
            var check = EquivalenceContinuousRoute.CheckIntercept(position, velocity, state, box.center, feet,
                speed, corridor, lead, EquivalenceContinuousRoute.ImpactFlightLimit,
                aim, EquivalenceContinuousRoute.ImpactContactMargin);
            string reason = "ready", blocker = "";
            // Conservar el orden de los filtros; el cálculo puro anterior solo aporta números al diagnóstico.
            if (state != SentinelState.Chase) reason = "state";
            else if (!pushValid) reason = "push_data";
            else if (body.linearVelocity.sqrMagnitude > .01f) reason = "box_moving";
            else if (box.max.y < obstacle.min.y || box.min.y > obstacle.max.y) reason = "height";
            else if (!EquivalenceShotGeometry.Visible(eye, _push.Range, boxCollider, _bodyBoxes, out var hiddenBy, aim))
            { reason = "visible"; blocker = hiddenBy ? hiddenBy.name : "range_or_ray"; }
            else if (check.Reason != "ready") reason = check.Reason;
            else
            {
                var colliders = _staticColliders.Where(c => c && c.enabled && c.gameObject.activeInHierarchy).ToArray();
                if (!EquivalenceShotGeometry.ClearSweep(box, check.End, colliders.Select(c => c.bounds), out int blocked))
                { reason = "sweep"; blocker = colliders[blocked].name; }
            }
            if (failure != null) reason = failure;
            if (!_impactCheckReasons.TryGetValue(actorKey, out string previous) || previous != reason)
            {
                _impactCheckReasons[actorKey] = reason;
                _emit("impact_check", actor, leg.Name, reason, position,
                    "distance=" + EquivalenceCsv.N(check.Distance) + ";lateral=" + EquivalenceCsv.N(check.Lateral)
                    + ";allowed=" + EquivalenceCsv.N(check.Allowed) + ";flight=" + EquivalenceCsv.N(check.Flight)
                    + ";fraction=" + EquivalenceCsv.N(check.Fraction) + ";end=" + Vector(check.End)
                    + ";velocity=" + Vector(velocity) + ";speed=" + EquivalenceCsv.N(speed) + ";lead=" + EquivalenceCsv.N(lead)
                    + ";corridor=" + EquivalenceCsv.N(corridor) + ";max_flight=" + EquivalenceCsv.N(EquivalenceContinuousRoute.ImpactFlightLimit)
                    + ";contact_margin=" + EquivalenceCsv.N(EquivalenceContinuousRoute.ImpactContactMargin)
                    + ";feet=" + Vector(feet) + ";eye=" + Vector(eye) + ";box=" + Vector(box.center) + ";aim=" + Vector(aim)
                    + ";body_velocity=" + Vector(body.linearVelocity) + ";state=" + state + ";blocker=" + blocker
                    + ";intercept_reason=" + check.Reason
                    + ";source_tick=" + step.Tick);
            }
            return reason == "ready";
        }

        public void ContinuousShotSubmitted(EquivalenceInputSequence source, in SimulationStep step)
        {
            if (!source.Continuous) return;
            var leg = source.Legs[source.Index];
            if (leg.Name != "C2_impacto" && leg.Name != "C3") return;
            var box = EquivalenceShotGeometry.BoxBounds(_targets[leg.Target].GetComponentInChildren<BoxCollider>());
            // fix9i: conservar 250 ms para aceptación/causa relayadas. C3 espera despeje;
            // C2 sigue esperando el Impact de la caja correcta, también en el cliente.
            source.Outcome.Begin(leg.Name, step.Time, box.center, Feet(Player), EquivalenceContinuousRoute.AimPoint(leg.Name, box),
                transportGrace: Authority ? 0 : .25, submittedTick: step.Tick);
        }

        public void ContinuousAuthorityEvent(EquivalenceInputSequence source, string name, string actor,
            string target, string value, string detail, in SimulationStep step)
        {
            if (!source.Continuous || !source.Outcome.Active) return;
            int tick = QaObservationMessage.EventTick(detail, -1);
            if (tick < 0) return;
            string logical = source.Outcome.Stage == "C3" ? "C3" : "C2";
            var fields = (detail ?? "").Split(';');
            if (name == "ability_result" && actor == "local" && value == ActionReason.Accepted.ToString()
                && fields.Contains("ability=Push") && fields.Contains("logical_target=" + logical))
                source.Outcome.AcceptPush((ulong)tick, step.Time,
                    EquivalenceShotGeometry.BoxBounds(_targets[logical].GetComponentInChildren<BoxCollider>()).center);
            if (name == "neutralized_cause" && fields.Contains("impactor_logical=" + logical))
                source.Outcome.ConfirmImpact(target, value, logical, (ulong)tick);
        }

        public void ObserveContinuousOutcome(EquivalenceInputSequence source, in SimulationStep step)
        {
            if (!source.Continuous || source.Failure != null) return;
            bool downed = Avatar ? Avatar.GetComponent<NetLife>().IsDowned : Offline.Life.State == PlayerLifeState.Downed;
            bool s2 = source.Outcome.Stage == "C3";
            var box = _targets[s2 ? "C3" : "C2"].GetComponentInChildren<BoxCollider>();
            var bounds = EquivalenceShotGeometry.BoxBounds(box);
            bool wasCleared = source.Outcome.ClearanceConfirmed;
            bool settled = s2 && source.Outcome.ObserveClearancePose(step.Time, bounds.center, box.transform.rotation)
                && (!Authority || (box.attachedRigidbody.linearVelocity.sqrMagnitude <= .01f
                    && box.attachedRigidbody.angularVelocity.sqrMagnitude <= .01f));
            string failure = source.Outcome.Observe(step.Time, downed,
                ContinuousState(s2 ? "S2" : "S1") == SentinelState.Neutralized, bounds.center,
                s2 && EquivalenceContinuousRoute.C3Cleared(bounds), settled);
            if (!wasCleared && source.Outcome.ClearanceConfirmed)
                _emit("route_clearance", "local", "C3", "1", bounds.center,
                    "min=" + Vector(bounds.min) + ";max=" + Vector(bounds.max) + ";source_tick=" + step.Tick);
            if (failure != null) source.Fail(failure == "derribado_en_ruta"
                ? failure + ":" + source.Legs[source.Index].Name : failure);
            if (EquivalenceContinuousRoute.S2Detected(ContinuousState("S2")))
                source.Fail("detectado_en_ruta:S2:" + source.Legs[source.Index].Name);
        }

        private void PlacePlayer(NetPlayer remote, Vector3 feet, string stage)
        {
            var avatar = remote ? remote : Avatar;
            var pose = new Pose(feet, Quaternion.identity);
            if (avatar)
            {
                var controller = avatar.GetComponent<NetworkCharacterController>();
                controller.Teleport(NetSpawnSelection.AvatarPosition(pose), pose.rotation);
                controller.Velocity = Vector3.zero; controller.Grounded = false;
            }
            else Player.GetComponent<FpsMotor>().Relocate(pose, Input, _pivot);
            UnityEngine.Physics.SyncTransforms();
            _emit("qa_teleport", remote ? "peer" : "local", stage, "1", feet, "preparacion_artificial");
        }

        // Puertos exclusivos del arnés CLI QA-N1b. Nunca se invocan en una partida normal.
        public Transform QaTarget(string id) => _targets[id];
        public string QaLabel(ManipulableBody body) => LogicalId(body.Id);
        public string QaCatalog(ManipulableBody body) => _bodyIds[body];
        public void QaResetPlan()
        {
            _legs.Clear(); _placements.Clear(); _bVisits.Clear(); _expulsionShots.Clear();
            _impactShots.Clear(); _impactBoxes.Clear(); _impactRetired.Clear();
            _impactReturns.Clear(); _impactCheckReasons.Clear();
            _c3Approaches.Clear();
        }
        public AbilityData QaPush => _push;
        public Vector3 QaFeet => Feet(Player);
        public void QaPlace(Vector3 feet, bool peer = false)
        {
            if (!Authority) return;
            var remote = peer ? NetPlayer.All.First(p => p && p.Object && p.Object.IsValid
                && p.Runner == Runner && !p.HasInputAuthority) : null;
            PlacePlayer(remote, feet, "QA-N1b");
        }
        public void QaPlaceBody(string id, Vector3 center)
        {
            if (!Authority) return;
            var target = _targets[id];
            var body = target.GetComponent<Rigidbody>();
            body.position = target.position = center;
            body.rotation = target.rotation = Quaternion.identity;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            UnityEngine.Physics.SyncTransforms();
            _emit("qa_body_place", "", id, "1", center, "preparacion_artificial;sin_impulso");
        }

        private void State(string name, string actor, string target, string value, Vector3 position, string detail = "")
        {
            string key = name + ":" + actor + ":" + target;
            if (_states.TryGetValue(key, out string previous) && previous == value) return;
            _states[key] = value;
            _emit(_observed ? name : "initial_" + name, actor, target, value, position, detail);
            if (_observed && Authority && (name == "gravity" || name == "downed"))
                _emit(name + "_confirmed", actor, target, value, position, detail);
        }

        public void Capture()
        {
            if (!CanCapture) return;
            bool a = Avatar ? (bool)NetMissionState.Current.FirstActivated : Director.Snapshot.First.IsActivated;
            bool b = Avatar ? (bool)NetMissionState.Current.SecondActivated : Director.Snapshot.Second.IsActivated;
            bool win = Avatar ? (bool)NetMissionState.Current.Completed : Director.Snapshot.IsCompleted;
            if (_targets.TryGetValue("A", out var first)) State("objective", "", "A", a ? "1" : "0", first.position);
            if (_targets.TryGetValue("B", out var second)) State("objective", "", "B", b ? "1" : "0", second.position);
            State("victory", "", "", win ? "1" : "0", Vector3.zero);
            foreach (var body in _bodies)
            {
                if (!body) continue;
                string id = _bodyIds[body];
                var rb = body.GetComponent<Rigidbody>();
                var net = body.GetComponent<NetGravityState>();
                bool gravity = net ? net.GravityState.IsActive : body.GravityState.IsActive;
                State("gravity", "", id, gravity ? "1" : "0", body.transform.position);
                _emit("body_pose", "", id, "", body.transform.position,
                    "rotation=" + Rotation(body.transform.rotation) + ";velocity=" + Vector(rb.linearVelocity)
                    + ";authority=" + Authority + ";mass=" + EquivalenceCsv.N(rb.mass));
            }
            foreach (var s in _sentinels)
            {
                if (!s) continue;
                var net = s.GetComponent<NetSentinel>();
                if (net && (!net.Object || !net.Object.IsValid)) continue;
                string state = net ? ((SentinelState)net.State).ToString() : s.State.ToString();
                State("sentinel", "", Id(s.Id), state, s.transform.position);
                State(!Authority && _observed ? "neutralized_snapshot" : "neutralized", "", Id(s.Id), state == "Neutralized" ? "1" : "0", s.transform.position,
                    Authority ? "causa_en_evento_autoritativo" : "causa_no_replicada");
                _emit("sentinel_pose", "", Id(s.Id), state, s.transform.position, "rotation=" + Rotation(s.transform.rotation));
            }
            if (Avatar)
            {
                foreach (var p in NetPlayer.All)
                {
                    if (!p || !p.Object || !p.Object.IsValid || p.Runner != Runner) continue;
                    var life = p.GetComponent<NetLife>();
                    string actor = Actor((ulong)p.Object.InputAuthority.PlayerId);
                    State("downed", actor, "", life.IsDowned ? "1" : "0", p.transform.position);
                    _emit("player_pose", actor, "", "", Feet(p.transform),
                        "velocity=" + Vector(p.GetComponent<NetworkCharacterController>().Velocity));
                    if (!Authority)
                    {
                        var ability = p.GetComponent<NetAbilities>();
                        State("result_snapshot", actor, "", ability.LastResultTick + ":" + (ActionReason)ability.LastResultReason,
                            p.transform.position, "puede_omitir_eventos_entre_snapshots;habilidad_y_causa_no_replicadas");
                    }
                }
            }
            else
            {
                State("downed", "local", "", Offline.Life.State == PlayerLifeState.Downed ? "1" : "0", Player.position);
                _emit("player_pose", "local", "", "", Feet(Player), "");
            }
            _observed = true;
        }

        public static string Vector(Vector3 v) => EquivalenceCsv.N(v.x) + ";" + EquivalenceCsv.N(v.y) + ";" + EquivalenceCsv.N(v.z);
        private static Vector3 Feet(Transform player)
        {
            var capsule = player.GetComponent<CharacterController>();
            return player.TransformPoint(capsule.center) - Vector3.up * (capsule.height * player.lossyScale.y * .5f);
        }
        private static string Rotation(Quaternion q) => EquivalenceCsv.N(q.x) + ";" + EquivalenceCsv.N(q.y) + ";"
            + EquivalenceCsv.N(q.z) + ";" + EquivalenceCsv.N(q.w);
        public void Dispose()
        {
            RestoreDeviceGate();
            foreach (var unsubscribe in _unsubscribe) unsubscribe();
            _unsubscribe.Clear();
        }
    }
}
