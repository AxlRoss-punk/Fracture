using System;
using System.Collections.Generic;
using System.Linq;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using Fracture.Offline;
using Fracture.Physics;
using Fusion;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Fracture.QA
{
    /// <summary>Lecturas comunes de N2. Preparaciones y aislamiento escriben poses solo en autoridad.</summary>
    internal sealed class N2QaWorld : IDisposable
    {
        [Serializable] public sealed class Body
        {
            public int catalog, id, sign;
            public ulong entity;
            public ulong expires;
            public bool gravity, latched, kinematic;
            public double gravityEnd;
            public float mass, recoveryDelay;
            public Vector3 position, velocity;
            public Quaternion rotation;
        }
        [Serializable] public sealed class Sentinel
        {
            public int catalog, id, sign;
            public ulong entity;
            public ulong expires, tick, immuneUntil;
            public string ai;
            public bool adhered, nav, support, kinematic, encounterActive, encounterKnown, canCatchLocal, gravity;
            public bool neutralizedLayers, qaIsolated;
            public float duration, immunity, recoveryTimeout, mass;
            public int layer;
            public float edgeDistance;
            public Vector3 position, velocity, colliderCenter;
            public Quaternion rotation;
        }
        [Serializable] public sealed class Actor
        {
            public int player, resultTick, pushReady, gravityReady;
            public uint magneticVersion;
            public string magneticReason, abilityReason;
            public bool hasInput, downed, receivedFire, receivedCapturing, inputMatchesContext;
            public int lifeGeneration, inputLifeGeneration;
            public Vector2 orientation, receivedOrientation;
            public Vector3 position;
        }
        public PlayerInputReader Input;
        public NetPlayer Local;
        public NetworkRunner Runner => Local ? Local.Runner : null;
        public OfflineSimulationDriver Driver;
        public MagnetismSceneConfig Config;
        public NetMagnetismWorld Network;
        public MagnetismSimulation Simulation;
        public MagnetismBody[] Bodies;
        public SentinelController[] Sentinels;
        public SentinelController Guardian;
        public MagnetismBody GuardianBox;
        public bool GuardianParked { get; private set; }
        private string _role = "Offline";
        public string Role => _role;
        public bool Authority => !Runner || Runner.IsServer;
        private OfflineTargetComposition _targets;
        private readonly List<Collider> _withdrawn = new List<Collider>();
        private Action<MagneticResolution> _resolved;
        private Action<SentinelNeutralized> _neutralized;
        private Action<BodyRecovered> _recovered;
        private RaycastManipulationWorld _recoveryWorld;
        private Fracture.UI.MagnetismHudView _hud;
        private readonly List<Action> _unsubscribeAbilities = new List<Action>();
        private readonly Dictionary<SentinelController, Vector3> _isolatedSentinels = new Dictionary<SentinelController, Vector3>();
        public bool Ready => Input && Input.isActiveAndEnabled && Config && Config.IsConfigured
            && (Local ? Runner && Runner.IsRunning && Local.Object && Local.Object.IsValid && Local.CampaignReady
                && Network && Network.IsReady : Driver && Driver.IsCampaignReady && Simulation != null);
        public Vector3 Feet
        {
            get
            {
                var t = Local ? Local.transform : Input.transform;
                var c = t.GetComponent<CharacterController>();
                return c ? t.TransformPoint(c.center) - Vector3.up * c.height * t.lossyScale.y * .5f : t.position;
            }
        }
        public Vector3 Eye => Local ? Local.transform.position
            + Vector3.up * EquivalenceWorld.Read<float>(Local.GetComponent<NetAbilities>(), "_eyeHeight") : _targets.CameraPivot.position;
        public int Players => Runner ? NetPlayer.All.Count(p => p && p.Object && p.Object.IsValid && p.Runner == Runner && p.CampaignReady) : 1;
        public MagnetismState State => Network ? Network.State : Simulation.Rules.State;
        public bool Gate => Network ? (bool)Network.GateOpen : Config.Mechanism.IsOpen;

        public bool Bind(Action<MagneticResolution> resolved, Action<SentinelNeutralized> neutralized, Action<BodyRecovered> recovered,
            Action<string> accepted)
        {
            Config = Object.FindObjectsByType<MagnetismSceneConfig>().FirstOrDefault(c => c.IsConfigured
                && c.gameObject.scene.name == "N2_CampoMagnetico");
            if (!Config) return false;
            Input = Object.FindObjectsByType<PlayerInputReader>().FirstOrDefault(i => i.isActiveAndEnabled && i.gameObject.scene == Config.gameObject.scene);
            if (!Input) return false;
            Local = NetPlayer.All.FirstOrDefault(p => p && p.Object && p.Object.IsValid && p.HasInputAuthority && p.CampaignReady);
            if (Local)
            {
                _role = Runner.IsServer ? "Host" : "Cliente";
                Network = NetMagnetismWorld.ForRunner(Runner);
                if (!Network) return false;
                Bodies = NetMagnetismBody.All.Where(b => b && b.Object && b.Object.IsValid && b.Runner == Runner)
                    .OrderBy(b => b.GetComponent<NetManipulableBody>().CatalogId).Select(b => b.GetComponent<MagnetismBody>()).Take(5).ToArray();
                Sentinels = NetSentinel.All.Where(s => s && s.TryGetComponent<NetSentinel>(out var n)
                    && n.Object && n.Object.IsValid && n.Runner == Runner && s.Data.Kind == SentinelKind.Sentinel
                    && n.CatalogId >= 1 && n.CatalogId <= 2)
                    .OrderBy(s => s.GetComponent<NetSentinel>().CatalogId).ToArray();
                Guardian = NetSentinel.All.FirstOrDefault(s => s && s.TryGetComponent<NetSentinel>(out var n)
                    && n.Object && n.Object.IsValid && n.Runner == Runner && s.Data.Kind == SentinelKind.Guardian);
                GuardianBox = NetMagnetismBody.All.Where(b => b && b.Object && b.Object.IsValid && b.Runner == Runner)
                    .OrderBy(b => b.GetComponent<NetManipulableBody>().CatalogId).Skip(5).FirstOrDefault()?.GetComponent<MagnetismBody>();
                if (Authority) Simulation = EquivalenceWorld.Read<MagnetismSimulation>(Network, "_simulation");
            }
            else
            {
                Driver = Object.FindObjectsByType<OfflineSimulationDriver>().FirstOrDefault(d => d.IsCampaignReady);
                _targets = Object.FindAnyObjectByType<OfflineTargetComposition>();
                if (!Driver || !_targets) return false;
                var offline = Driver.GetComponent<OfflineMagnetismComposition>();
                if (!offline || !offline.IsReady) return false;
                Simulation = EquivalenceWorld.Read<MagnetismSimulation>(offline, "_simulation");
                // Catálogo histórico E/F/G/S: M1–M5 y S1/S2. D-053 añade Caja_07/S4 al final;
                // se observan por el banco de escena sin cambiar objetivos ni métricas de estos casos.
                Bodies = Config.OfflineBodies.Take(5).ToArray();
                Sentinels = Object.FindObjectsByType<SentinelController>().Where(s => s.isActiveAndEnabled
                    && s.gameObject.scene == Config.gameObject.scene && s.Data.Kind == SentinelKind.Sentinel
                    && (s.Id.Value == 1000 || s.Id.Value == 1001)).OrderBy(s => s.Id.Value).ToArray();
                Guardian = Object.FindObjectsByType<SentinelController>().FirstOrDefault(s => s.isActiveAndEnabled
                    && s.gameObject.scene == Config.gameObject.scene && s.Data.Kind == SentinelKind.Guardian);
                GuardianBox = Config.OfflineBodies.Skip(5).FirstOrDefault();
            }
            if (Bodies.Length != 5 || Bodies.Any(b => !b) || Sentinels.Length != 2 || (Authority && Simulation == null)) return false;
            _hud = Object.FindObjectsByType<Fracture.UI.MagnetismHudView>().FirstOrDefault(h => h.isActiveAndEnabled && h.gameObject.scene == Config.gameObject.scene);
            // No asumir que M4/M5 cambiaron de índice por su ubicación en escena.
            if (Mathf.Abs(Bodies[3].Body.mass - 25) > .01f || Mathf.Abs(Bodies[4].Body.mass - 60) > .01f)
                throw new InvalidOperationException("Catálogo N2 inesperado: M4=25 kg y M5=60 kg requeridos.");
            _resolved = resolved; _neutralized = neutralized; _recovered = recovered;
            if (Authority)
            {
                Simulation.Resolved += _resolved;
                foreach (var s in Sentinels) s.Neutralized += _neutralized;
                if (Guardian) Guardian.Neutralized += _neutralized;
                _recoveryWorld = Driver ? _targets.World : NetPhysicsWorld.Instance.World as RaycastManipulationWorld;
                if (_recoveryWorld) _recoveryWorld.BodyRecovered += _recovered;
                for (int i = 0; i < Bodies.Length + Sentinels.Length; ++i)
                {
                    var body = i < Bodies.Length ? Bodies[i].GetComponent<ManipulableBody>() : Sentinels[i - Bodies.Length].GetComponent<ManipulableBody>();
                    string label = i < Bodies.Length ? "M" + (i + 1) : "S" + (i - Bodies.Length + 1);
                    Action<ManipulationCapabilities> handler = kind => accepted("target=" + label + ";kind=" + kind);
                    body.ManipulationAccepted += handler;
                    _unsubscribeAbilities.Add(() => { if (body) body.ManipulationAccepted -= handler; });
                }
                foreach (var label in new[] { "G", "Caja_06" })
                {
                    var target = label == "G" ? (Component)Guardian : GuardianBox;
                    if (!target) continue;
                    var body = target.GetComponent<ManipulableBody>();
                    Action<ManipulationCapabilities> handler = kind => accepted("target=" + label + ";kind=" + kind);
                    body.ManipulationAccepted += handler;
                    _unsubscribeAbilities.Add(() => { if (body) body.ManipulationAccepted -= handler; });
                }
            }
            return Ready;
        }
        public Body[] ReadBodies() => Bodies.Select((b, i) => ReadBody(b, i + 1)).ToArray();
        public Body ReadGuardianBox() => GuardianBox ? ReadBody(GuardianBox, 6) : null;
        private Body ReadBody(MagnetismBody b, int catalog)
        {
            var net = b.GetComponent<NetMagnetismBody>();
            var m = b.GetComponent<ManipulableBody>();
            var gravity = !Authority && b.TryGetComponent<NetGravityState>(out var g) ? g.GravityState : m.GravityState;
            return new Body { catalog = catalog, id = net ? net.MagneticId : catalog, entity = m.Id.Value, sign = (int)(net ? net.Polarity : b.Polarity),
                expires = net ? (ulong)net.ExpiresTick : 0, latched = net ? (bool)net.Attached : b.IsLatched,
                mass = b.Body.mass, kinematic = b.Body.isKinematic, gravity = gravity.IsActive, gravityEnd = gravity.ExpiresAt,
                position = Authority ? b.Body.position : b.transform.position, rotation = Authority ? b.Body.rotation : b.transform.rotation,
                velocity = b.Body.isKinematic ? Vector3.zero : b.Body.linearVelocity, recoveryDelay = m.Data ? m.Data.RecoveryDelay : 0 };
        }
        public Sentinel[] ReadSentinels(ulong tick) => Sentinels.Select((s, i) => ReadSentinel(s, i + 1, tick)).ToArray();
        public Sentinel ReadGuardian(ulong tick) => Guardian ? ReadSentinel(Guardian, 3, tick) : null;
        private Sentinel ReadSentinel(SentinelController s, int catalog, ulong tick)
        {
            var n = s.GetComponent<NetSentinel>(); var rb = s.AdhesionBody; var agent = s.GetComponent<NavMeshAgent>();
            var id = n ? checked((int)n.Object.Id.Raw) : 0;
            // Registro Offline no ordena FindObjectsByType: resolver la identidad por referencia, solo lectura.
            var states = Simulation == null ? null : EquivalenceWorld.Read<System.Collections.IDictionary>(Simulation, "_sentinels");
            if (!n && states != null)
                foreach (System.Collections.DictionaryEntry pair in states)
                    if (ReferenceEquals(pair.Value.GetType().GetField("Target").GetValue(pair.Value), s)) id = (int)pair.Key;
            var adhesion = Simulation?.Rules.Adhesion(id);
            bool support = HasSupport(s);
            var manipulable = s.GetComponent<ManipulableBody>();
            var gravity = !Authority && s.TryGetComponent<NetGravityState>(out var g) ? g.GravityState : manipulable.GravityState;
            var collider = s.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger && c.attachedRigidbody == rb);
            return new Sentinel { catalog = n ? n.CatalogId : catalog, id = id, entity = s.Id.Value, sign = (int)(n ? n.AdhesionSign : s.Polarity),
                expires = n ? n.AdhesionExpiresTick : s.AdhesionExpiresTick, tick = n ? n.StateTick : tick,
                immuneUntil = adhesion?.ImmuneUntilTick ?? 0, ai = n ? ((SentinelState)n.State).ToString() : s.State.ToString(),
                adhered = n ? (bool)n.Adhered : s.IsAdhered, kinematic = rb.isKinematic, nav = agent.isActiveAndEnabled && agent.isOnNavMesh,
                support = support, duration = s.AdhesionSeconds, immunity = s.AdhesionImmunitySeconds, recoveryTimeout = s.Data.StrandedTime,
                edgeDistance = NavMesh.FindClosestEdge(rb.position, out var edge, NavMesh.AllAreas) ? edge.distance : -1,
                encounterKnown = Authority, encounterActive = Authority && s.EncounterActive, mass = rb.mass, gravity = gravity.IsActive,
                qaIsolated = Authority && _isolatedSentinels.ContainsKey(s),
                canCatchLocal = Authority && s.CanCatchTarget(Local ? Local.transform : Input.transform, Feet + Vector3.up),
                layer = s.gameObject.layer,
                colliderCenter = collider ? collider.bounds.center : rb.worldCenterOfMass,
                neutralizedLayers = s.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.attachedRigidbody == rb)
                    .All(c => c.gameObject.layer == 11),
                position = Authority ? rb.position : s.transform.position, rotation = Authority ? rb.rotation : s.transform.rotation,
                velocity = rb.isKinematic ? Vector3.zero : rb.linearVelocity };
        }
        private static bool HasSupport(SentinelController s)
        {
            var collider = s.GetComponentsInChildren<Collider>().FirstOrDefault(c => c.enabled && !c.isTrigger && c.attachedRigidbody == s.AdhesionBody);
            if (!collider) return false;
            var bottom = new Vector3(collider.bounds.center.x, collider.bounds.min.y + .02f, collider.bounds.center.z);
            return UnityEngine.Physics.RaycastAll(bottom, Vector3.down, .35f, ~0, QueryTriggerInteraction.Ignore)
                .Any(h => h.rigidbody != s.AdhesionBody);
        }
        public Actor[] ReadActors() => Runner ? NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid && p.Runner == Runner)
            .Select(p => { var a = p.GetComponent<NetAbilities>(); var life = p.GetComponent<NetLife>();
                bool received = p.GetInput(out NetPlayerInput input);
                return new Actor { player = p.Object.InputAuthority.PlayerId,
                hasInput = received, orientation = new Vector2(p.Yaw, p.Pitch), position = p.transform.position,
                receivedFire = received && input.Buttons.IsSet(NetPlayerInput.ButtonFire),
                receivedCapturing = received && (bool)input.Capturing,
                inputMatchesContext = received && input.MatchesContext(life ? life.LifeGeneration : 0, p.CampaignEpoch),
                receivedOrientation = received ? new Vector2(input.Yaw, input.Pitch) : Vector2.zero,
                downed = life && life.IsDowned, lifeGeneration = life ? life.LifeGeneration : 0,
                inputLifeGeneration = received ? input.LifeGeneration : -1,
                resultTick = a.LastResultTick, abilityReason = ((ActionReason)a.LastResultReason).ToString(),
                pushReady = a.PushReadyTick, gravityReady = a.GravityReadyTick,
                magneticReason = ((MagneticReason)a.MagneticResultReason).ToString(), magneticVersion = a.MagneticResultVersion }; }).ToArray()
            : new[] { new Actor { player = 1, position = Feet, lifeGeneration = checked((int)Driver.Abilities.Generation),
                downed = !Driver.Abilities.IsActive } };
        public string HudText
        {
            get
            {
                var text = _hud ? EquivalenceWorld.Read<TMPro.TMP_Text>(_hud, "_text") : null;
                return text && text.isActiveAndEnabled && text.gameObject.activeInHierarchy ? text.text : "";
            }
        }
        public Transform Target(string name)
        {
            if (name != null && name.Length == 2 && name[0] == 'M' && name[1] >= '1' && name[1] <= '5') return Bodies[name[1] - '1'].transform;
            if (name == "S1" || name == "S2") return Sentinels[name[1] - '1'].transform;
            if (name == "G" && Guardian) return Guardian.transform;
            if (name == "Caja_06" && GuardianBox) return GuardianBox.transform;
            throw new ArgumentException("Objetivo QA desconocido: " + name);
        }
        public Vector3 Aim(string name)
        {
            var t = Target(name);
            return t.TryGetComponent<SentinelController>(out _) ? t.position + Vector3.up : t.position;
        }

        [Serializable] public sealed class ActionProbe
        {
            public bool ok, crossesGuardian;
            public string reason = "Unavailable", action, target, ability, collider = "";
            public int player, lifeGeneration, targetId;
            public float distance, range;
            public Vector3 origin, aim;
        }

        /// <summary>CK: consulta en autoridad, sin encolar ni aplicar acciones. El permiso no sustituye al del juego.</summary>
        public ActionProbe Probe(int player, string action, string target, AbilityKind ability, ulong tick)
        {
            if (!Authority) throw new InvalidOperationException("Probe requiere autoridad.");
            var result = new ActionProbe { player = player, action = action, target = target, ability = ability.ToString() };
            if (!Ready || Simulation == null) return result;
            NetAbilities net = null;
            if (Runner)
            {
                var actor = NetPlayer.All.FirstOrDefault(p => p && p.Object && p.Object.IsValid
                    && p.Runner == Runner && p.Object.InputAuthority.PlayerId == player && p.CampaignReady);
                if (!actor) return result;
                net = actor.GetComponent<NetAbilities>();
                var life = actor.GetComponent<NetLife>();
                result.lifeGeneration = life ? life.LifeGeneration : 0;
                var service = EquivalenceWorld.Read<AbilityService>(net, "_service");
                if (service == null || !service.IsActive || (life && life.IsDowned)) return result;
                result.origin = actor.transform.position + Vector3.up * EquivalenceWorld.Read<float>(net, "_eyeHeight");
            }
            else
            {
                if (!Driver.Abilities.IsActive) return result;
                result.lifeGeneration = checked((int)Driver.Abilities.Generation);
                result.origin = Eye;
            }
            if (action == "reset") { result.ok = true; result.reason = "Accepted"; return result; }
            var expected = Target(target);
            result.aim = Aim(target);
            Vector3 forward = (result.aim - result.origin).normalized;
            if (Guardian && Guardian.State == SentinelState.Neutralized)
            {
                var ray = new Ray(result.origin, forward);
                result.crossesGuardian = Guardian.GetComponentsInChildren<Collider>()
                    .Any(c => c.enabled && !c.isTrigger && c.Raycast(ray, out _, Vector3.Distance(result.origin, result.aim)));
            }
            if (ability == AbilityKind.Magnetism)
            {
                result.range = Config.Data.Settings.Range;
                if (UnityEngine.Physics.Raycast(result.origin, forward, out var hit, Mathf.Infinity,
                    Config.RayLayers, QueryTriggerInteraction.Ignore))
                { result.collider = hit.collider.name; result.distance = hit.distance; }
                result.ok = Simulation.TryQuery(result.origin, forward, out int id, out var reason, out var owner)
                    && owner && owner.transform == expected;
                result.targetId = id;
                result.reason = reason == MagneticReason.Accepted && !result.ok ? "OtherTarget" : reason.ToString();
            }
            else
            {
                var data = net ? EquivalenceWorld.Read<AbilityData>(net, ability == AbilityKind.Gravity ? "_gravity" : "_push")
                    : ability == AbilityKind.Gravity ? _targets.GravityAbility : _targets.Ability;
                result.range = data.Range;
                var query = _recoveryWorld.Query(new TargetQuery(result.origin, forward, data.Range, data.Capability));
                result.distance = query.Distance;
                result.ok = query.IsValid && query.Target is Component component && component.transform == expected;
                result.reason = query.IsValid ? (result.ok ? "Accepted" : "OtherTarget") : query.Reason.ToString();
                bool cooldown = net ? (ability == AbilityKind.Gravity ? net.GravityReadyTick : net.PushReadyTick) > (long)tick
                    : Driver.Abilities.GetState(ability).ReadyAt > Driver.SimulationTime;
                if (cooldown) { result.ok = false; result.reason = "Cooldown"; }
            }
            return result;
        }

        /// <summary>Micropreparaciones identificadas en la orden; nunca carga, captura, neutraliza ni dispara.</summary>
        public string Prepare(string fixture, string target, Vector3 position, float? yaw = null)
        {
            if (!Authority) throw new InvalidOperationException("Preparación prohibida en proxy cliente.");
            if (fixture == "sentinel-park" || fixture == "sentinel-unpark")
            {
                if (target != "S1" && target != "S2") throw new ArgumentException("Aislamiento requiere S1/S2; nunca G.");
                var sentinel = Target(target).GetComponent<SentinelController>();
                if (fixture == "sentinel-unpark")
                {
                    if (!_isolatedSentinels.Remove(sentinel)) throw new InvalidOperationException("Centinela no aislado.");
                    return "ARTIFICIAL;sentinel-unpark;objetivo=" + target + ";IA-normal-restaurada";
                }
                if (sentinel.State == SentinelState.Neutralized)
                    return "ARTIFICIAL;sentinel-park;omitido-neutralizado;objetivo=" + target;
                // La pose sola no aísla: la patrulla vuelve al puesto y captura al operador al analizar C1.
                var detail = Prepare("sentinel", target, position, yaw);
                _isolatedSentinels[sentinel] = sentinel.AdhesionBody.position;
                return "ARTIFICIAL;sentinel-park;pose-mantenida;" + detail;
            }
            if (fixture == "guardian-park")
            {
                if (!Guardian) throw new InvalidOperationException("SIN EVIDENCIA: Guardián ausente; requiere build CO.");
                // Aislamiento exclusivo E/F/S: posición fuera de sus rutas y encuentro detenido cada paso.
                var agent = Guardian.GetComponent<NavMeshAgent>();
                Guardian.SetEncounterActive(false);
                if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || !agent.Warp(new Vector3(9, 0, 54)))
                    throw new InvalidOperationException("SIN EVIDENCIA: aparcamiento del Guardián sin NavMesh.");
                Guardian.AdhesionBody.position = agent.nextPosition; Guardian.transform.position = agent.nextPosition;
                GuardianParked = true; MaintainQaIsolation();
                UnityEngine.Physics.SyncTransforms();
                return "ARTIFICIAL;guardian-park;encuentro-inactivo-mantenido;pose=" + agent.nextPosition;
            }
            if (yaw.HasValue && (fixture != "sentinel" || float.IsNaN(yaw.Value) || float.IsInfinity(yaw.Value)))
                throw new ArgumentException("Yaw requiere fixture sentinel y grados finitos.");
            var t = Target(target); var rb = t.GetComponent<Rigidbody>(); var before = rb.position;
            if (fixture == "body")
            {
                if (!t.TryGetComponent<MagnetismBody>(out var b) || b.IsLatched)
                    throw new InvalidOperationException("Preparación requiere caja libre; retirar por entrada normal.");
                rb.position = position; t.position = position;
                rb.linearVelocity = rb.angularVelocity = Vector3.zero; rb.WakeUp();
            }
            else if (fixture == "dynamic-air")
            {
                var s = t.GetComponent<SentinelController>();
                if (!s || s.IsAdhered || s.State != SentinelState.Manipulated || rb.isKinematic)
                    throw new InvalidOperationException("SIN EVIDENCIA: elevar pose exige empuje previo y estado Manipulated dinámico.");
                rb.position += Vector3.up * 1.5f; t.position = rb.position; rb.WakeUp();
            }
            else if (fixture == "sentinel" || fixture == "edge")
            {
                var s = t.GetComponent<SentinelController>(); var agent = t.GetComponent<NavMeshAgent>();
                if (!s || s.IsAdhered || s.State == SentinelState.Neutralized || !agent.isActiveAndEnabled || !agent.isOnNavMesh)
                    throw new InvalidOperationException("SIN EVIDENCIA: preparación necesita Centinela navegando.");
                if (fixture == "edge")
                {
                    if (!NavMesh.FindClosestEdge(rb.position, out var edge, NavMesh.AllAreas))
                        throw new InvalidOperationException("SIN EVIDENCIA: no hay borde de NavMesh.");
                    position = edge.position - edge.normal * .12f;
                }
                if (!agent.Warp(position)) throw new InvalidOperationException("SIN EVIDENCIA: Warp rechazado.");
                rb.position = agent.nextPosition; t.position = rb.position;
                if (yaw.HasValue)
                {
                    var rotation = Quaternion.Euler(0f, yaw.Value, 0f);
                    rb.rotation = rotation;
                    // NavMeshAgent comparte este transform; sincronizarlo también antes del próximo tick de IA.
                    t.rotation = rotation;
                    // SentinelController reescribe la pose cada tick desde _navigationRotation (SynchronizeNavigationPose):
                    // sin fijarlo, el rumbo vuelve al de la patrulla en el tick siguiente (i_N2_All_g2: rot y=1,0 tras yaw=0) (Claude, 25-nov).
                    var navigation = typeof(SentinelController).GetField("_navigationRotation",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (navigation == null) throw new InvalidOperationException("SIN EVIDENCIA: _navigationRotation no disponible.");
                    navigation.SetValue(s, rotation);
                }
            }
            else if (fixture == "withdraw-support")
            {
                var s = t.GetComponent<SentinelController>();
                if (!s || !s.IsAdhered) throw new InvalidOperationException("SIN EVIDENCIA: retirar apoyo exige adhesión observada.");
                var hits = UnityEngine.Physics.RaycastAll(rb.position + Vector3.up * .15f, Vector3.down, .7f, ~0, QueryTriggerInteraction.Ignore);
                var support = hits.Where(h => !h.rigidbody && h.collider.enabled).OrderBy(h => h.distance).FirstOrDefault().collider;
                if (!support) throw new InvalidOperationException("SIN EVIDENCIA: apoyo no identificado.");
                var bounds = support.bounds;
                _withdrawn.Add(support); support.enabled = false;
                UnityEngine.Physics.SyncTransforms();
                return "retirar-soporte;objeto=" + support.name + ";bounds=" + bounds + ";centinela=" + target;
            }
            else throw new ArgumentException("Preparación desconocida.");
            UnityEngine.Physics.SyncTransforms();
            return fixture + ";objetivo=" + target + ";antes=" + before.ToString("F4") + ";despues=" + rb.position.ToString("F4")
                + (yaw.HasValue ? ";yaw=" + yaw.Value.ToString("F4", System.Globalization.CultureInfo.InvariantCulture) : "");
        }
        public void MaintainQaIsolation()
        {
            if (GuardianParked && Authority && Guardian) Guardian.SetEncounterActive(false);
            if (!Authority) return;
            foreach (var pair in _isolatedSentinels)
            {
                var sentinel = pair.Key;
                if (!sentinel || sentinel.IsAdhered || sentinel.State == SentinelState.Neutralized) continue;
                var agent = sentinel.GetComponent<NavMeshAgent>();
                if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || !agent.Warp(pair.Value)) continue;
                sentinel.AdhesionBody.position = agent.nextPosition;
                sentinel.transform.position = agent.nextPosition;
            }
        }
        public void Dispose()
        {
            _isolatedSentinels.Clear();
            foreach (var support in _withdrawn) if (support) support.enabled = true;
            if (Simulation != null) Simulation.Resolved -= _resolved;
            if (Sentinels != null) foreach (var s in Sentinels) if (s) s.Neutralized -= _neutralized;
            if (Guardian) Guardian.Neutralized -= _neutralized;
            if (_recoveryWorld) _recoveryWorld.BodyRecovered -= _recovered;
            foreach (var unsubscribe in _unsubscribeAbilities) unsubscribe();
            _unsubscribeAbilities.Clear();
        }
    }
}
