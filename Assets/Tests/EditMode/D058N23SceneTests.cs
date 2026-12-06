using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using PhysicsApi = UnityEngine.Physics;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    // B8f: escenas guardadas, sin Runner, Play ni Simulate. Los contactos siguen pendientes de QA jugada.
    [TestFixture, Category("Escena"), Category("D058N23Scene")]
    public sealed class D058N23SceneTests
    {
        private const string Folder = "Assets/00_Scenes/Campana/D058/";
        [ThreadStatic] private static Context _current;

        // B8h-fix1: regresión de la suposición fallida, no prueba de inexistencia de un rodeo.
        // Sin abrir la barrera ni conceder permisos. Q6a/Q4b siguen guiados hasta validar
        // todos los segmentos de una ruta declarada y sus efectos en Player.
        [TestCase("Parte_2001"), TestCase("Parte_2002"), TestCase("Parte_2003")]
        public void B8h_AproximacionDirectaDesdeSemillaN2_NoAcreditaRutaDeRecogida(string partName)
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                Vector3 spawn = new Vector3(-2, 0, 3), eye = spawn + Vector3.up * 1.6f;
                var part = c.Named(partName);
                var target = part.GetComponentsInChildren<Collider>().First(col => col.enabled && !col.isTrigger);
                Vector3 direction = target.bounds.center - eye;
                Check(target.bounds.IntersectRay(new Ray(eye, direction.normalized), out float entry), Is.True, partName);
                var blockers = PhysicsApi.RaycastAll(eye, direction.normalized, entry, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => c.Solid(h.collider) && !h.collider.transform.IsChildOf(part)
                        && !h.collider.GetComponentInParent<CharacterController>() && h.distance < entry - .02f).ToArray();
                Check(blockers, Is.Not.Empty, "Parte ocluida desde la semilla; " + partName);
                Vector3 goal = part.position; goal.y = spawn.y;
                // Se detiene ANTES de la pieza: el collider de la recogida no prueba un muro intermedio.
                goal -= (goal - spawn).normalized * 1.8f;
                Check(c.SweepBlocked(spawn, goal), Is.True, "Tramo directo bloqueado antes de " + partName);
                Check(D058QaClosureContract.CanAuto("Q6a", "N2", "Offline"), Is.False, "Sin ruta Q6a acreditada");
                Check(D058QaClosureContract.CanAuto("Q4b", "N2", "Host"), Is.False, "Sin ruta/captura Q4b acreditadas");
            });
        }

        // Toda aserción conserva el contexto geométrico, incluso las de referencias/datos.
        private static void Check<T>(T actual, NUnit.Framework.Constraints.IResolveConstraint constraint, string message,
            [CallerMemberName] string caller = "", [CallerLineNumber] int line = 0)
        {
            Assert.That(actual, constraint, message + " [" + caller + ":" + line + "]\n" + _current?.Diagnostic);
        }

        [TestCase(2), TestCase(3)]
        public void Jefes_YCuerposNecesarios_CompartenIdentidadesDatosYPosesOfflineFusion(int level)
        {
            WithScene(level, c =>
            {
                Check(c.Profile.Uses(CampaignSystems.BossPermissions | CampaignSystems.Energy
                    | CampaignSystems.ManualSaves), Is.True, "Comprobar c.Profile.Uses(CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.ManualSaves)");
                var source = c.One<BossUnlockSceneConfig>();
                Check(source.Level, Is.EqualTo((LevelId)level), "Comprobar source.Level");
                Check(Reference(source, "_data"), Is.SameAs(Load<BossUnlockData>("Assets/_SO/D058/BossUnlockData_D058.asset")), "Comprobar Reference(source, \"_data\")");
                var row = source.Capture().Single(r => r.Level == (LevelId)level);
                Check(row.Actor, Is.EqualTo(c.Boss.Id), "Comprobar row.Actor");
                Check(row.Actor.Value, Is.EqualTo(1002UL), "Comprobar row.Actor.Value");
                Check(row.Bit, Is.EqualTo(level == 2 ? 2 : 4), "Comprobar row.Bit");
                Check(row.Grants, Is.EqualTo(level == 2 ? AbilityPermissionMask.Magnetism : AbilityPermissionMask.Wind), "Comprobar row.Grants");
                c.Common(source); c.Common(c.One<BossPermissionGate>()); c.Common(c.One<MagnetismSceneConfig>());
                Check(c.Boss.Data.IsValid, Is.True, "Comprobar c.Boss.Data.IsValid");
                if (level == 2)
                {
                    Check(c.Boss.Data.Kind, Is.EqualTo(SentinelKind.Guardian), "Comprobar c.Boss.Data.Kind");
                    Check(c.Boss.Data.ActivationPolicy, Is.EqualTo(SentinelActivationPolicy.AtStart), "Comprobar c.Boss.Data.ActivationPolicy");
                    Check(c.Boss.Data, Is.SameAs(Load<SentinelData>("Assets/_SO/D058/SentinelData_Guardian_D058.asset")), "Comprobar c.Boss.Data");
                }
                Component[] actors = References(c.Driver, "_sentinels"), network = References(c.Layout, "_sentinelTemplates");
                Check(network, Is.EqualTo(actors), "Comprobar network");
                Check(actors, Is.EquivalentTo(c.All<SentinelController>()), "Comprobar actors");
                Check(actors, Does.Contain(c.Boss), "Comprobar actors");
                var gateway = c.Type("Fracture.Networking.FusionAdapter.FusionSessionGateway");
                Check(Reference(gateway, "_layout"), Is.SameAs(c.Layout), "Comprobar Reference(gateway, \"_layout\")");
                var avatar = (Component)Reference(gateway, "_playerPrefab");
                var netAbilities = avatar.GetComponents<MonoBehaviour>().Single(m => m && m.GetType().FullName
                    == "Fracture.Networking.FusionAdapter.NetAbilities");
                Check(Reference(netAbilities, "_push"), Is.SameAs(Reference(c.Targets, "_ability")), "Comprobar Reference(netAbilities, \"_push\")");
                Check(Reference(netAbilities, "_gravity"), Is.SameAs(Reference(c.Targets, "_gravityAbility")), "Comprobar Reference(netAbilities, \"_gravity\")");
                Check(c.Driver.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName
                    == "Fracture.Offline.OfflineMagnetismComposition"), Is.True, "Comprobar c.Driver.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName == \"Fracture.Offline.OfflineMagnetismComposition\")");
                Check(c.MissionPrefab.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName
                    == "Fracture.Networking.FusionAdapter.NetMagnetismWorld"), Is.True, "Comprobar c.MissionPrefab.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName == \"Fracture.Networking.FusionAdapter.NetMagnetismWorld\")");
                var bossEntry = CatalogEntry(c.Layout, "TryGetSentinel", Array.IndexOf(network, c.Boss));
                Check(Entry(bossEntry, "Id"), Is.EqualTo(c.Boss.Id), "Comprobar Entry(bossEntry, \"Id\")");
                Check(Entry(bossEntry, "Data"), Is.SameAs(c.Boss.Data), "Comprobar Entry(bossEntry, \"Data\")");
                Check(Entry(bossEntry, "Pose"), Is.EqualTo(new Pose(c.Boss.transform.position, c.Boss.transform.rotation)), "Comprobar Entry(bossEntry, \"Pose\")");
                Check(Entry(bossEntry, "Mass"), Is.EqualTo(c.Boss.Data.BodyMassOverride > 0
                    ? c.Boss.Data.BodyMassOverride : c.Boss.GetComponent<Rigidbody>().mass), "Comprobar Entry(bossEntry, \"Mass\")");
                Component[] templates = References(c.Layout, "_bodyTemplates");
                Check(templates, Is.EquivalentTo(References(c.Targets, "_initialBodies")
                    .Where(b => !b.GetComponent<SentinelController>())), "Comprobar templates");
                Check((bool)c.Layout.GetType().GetProperty("IsComplete").GetValue(c.Layout), Is.True, "Comprobar (bool)c.Layout.GetType().GetProperty(\"IsComplete\").GetValue(c.Layout)");
                foreach (var body in templates.Cast<ManipulableBody>())
                {
                    object entry = CatalogEntry(c.Layout, "TryGetBody", Array.IndexOf(templates, body));
                    Check(Entry(entry, "Pose"), Is.EqualTo(new Pose(body.transform.position, body.transform.rotation)), body.name);
                    Check(Entry(entry, "Data"), Is.SameAs(body.Data), "Comprobar Entry(entry, \"Data\")");
                    Check(Entry(entry, "Mass"), Is.EqualTo(body.GetComponent<Rigidbody>().mass), "Comprobar Entry(entry, \"Mass\")");
                    Check(Entry(entry, "Scale"), Is.EqualTo(body.transform.lossyScale), "Comprobar Entry(entry, \"Scale\")");
                    Check(Entry(entry, "Magnetic"), Is.EqualTo(body.GetComponent<MagnetismBody>() != null), "Comprobar Entry(entry, \"Magnetic\")");
                }
                Check(c.One<MagnetismSceneConfig>().OfflineBodies.Select(b => b.GetComponent<ManipulableBody>()),
                    Is.SubsetOf(templates), "Comprobar c.One<MagnetismSceneConfig>().OfflineBodies.Select(b => b.GetComponent<ManipulableBody>())");
                if (level == 3)
                {
                    c.Common(c.One<WindSceneConfig>());
                    Check(c.One<WindSceneConfig>().OfflineBodies.Select(b => b.Manipulable), Is.EquivalentTo(templates), "Comprobar c.One<WindSceneConfig>().OfflineBodies.Select(b => b.Manipulable)");
                    Check(c.Driver.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName
                        == "Fracture.Offline.OfflineWindComposition"), Is.True, "Comprobar c.Driver.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName == \"Fracture.Offline.OfflineWindComposition\")");
                    var windPrefab = (Component)Reference(gateway, "_windWorldPrefab");
                    Check(windPrefab, Is.Not.Null, "Comprobar windPrefab");
                    Check(windPrefab.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName
                        == "Fracture.Networking.FusionAdapter.NetWindWorld"), Is.True, "Comprobar windPrefab.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName == \"Fracture.Networking.FusionAdapter.NetWindWorld\")");
                }
            });
        }

        [TestCase(2), TestCase(3)]
        public void Jefe_AccesibleAntesDeSuConcesion_YConSolucionAmbientalConEmpujeHeredado(int level)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                var rules = c.Progression(false);
                Check(rules.Permissions.Allows(AbilityKind.Push) && rules.Permissions.Allows(AbilityKind.Gravity), Is.True, "Comprobar rules.Permissions.Allows(AbilityKind.Push) && rules.Permissions.Allows(AbilityKind.Gravity)");
                Check(rules.Permissions.Allows(c.RequiredAbility), Is.False, "Comprobar rules.Permissions.Allows(c.RequiredAbility)");
                var push = (AbilityData)Reference(c.Targets, "_ability");
                var body = c.Boss.GetComponent<ManipulableBody>();
                Check(body && (body.Capabilities & ManipulationCapabilities.Push) != 0, Is.True, "Comprobar body && (body.Capabilities & ManipulationCapabilities.Push) != 0");
                Check(push.IsValid && push.Kind == AbilityKind.Push, Is.True, "Comprobar push.IsValid && push.Kind == AbilityKind.Push");
                float mass = c.Boss.Data.BodyMassOverride > 0 ? c.Boss.Data.BodyMassOverride : c.Boss.GetComponent<Rigidbody>().mass;
                Check(mass, Is.LessThanOrEqualTo(push.MaxMass), "Comprobar mass");
                Check(push.Impulse, Is.GreaterThan(0), "Comprobar push.Impulse");
                var route = new FloorRoute(c, c.Entrance, 17.5f);
                Check(route.CanAim(c.Boss.transform, push.Range), Is.True, "Jefe alcanzable por el primer sólido del rayo antes de la barrera.");
                var agent = c.Boss.GetComponent<NavMeshAgent>();
                Check(agent, Is.Not.Null, "Comprobar agent");
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                Vector3 start = Sample(c.Boss.transform.position, c.Boss.Data.NavMeshSnapDistance, filter);
                foreach (var point in c.Boss.CapturePatrolPoints())
                {
                    Check(point.position.z, Is.LessThan(18f), "Patrulla anterior a la concesión.");
                    Check(HasPath(start, Sample(point.position, c.Boss.Data.NavMeshSnapDistance, filter), filter), Is.True, "Comprobar HasPath(start, Sample(point.position, c.Boss.Data.NavMeshSnapDistance, filter), filter)");
                }
                Check(NominalImpact(c, route, push) || c.Boss.CaptureNeutralizationZones()
                    .Any(zone => ReachableFall(c, zone, start, filter, agent.radius)), Is.True,
                    "Pieza con impulso nominal neutralizante y corredor libre, o borde de caída anterior a la barrera.");
                // Evidencia geométrica/nominal: no se llama a Neutralize ni se inyecta un contacto de PhysX.
            });
        }

        [TestCase(2), TestCase(3)]
        public void Compuerta_CierraTodaLaSeccionFisica_YAbreSoloConLaConcesionDelJefe(int level)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                var gate = c.One<BossPermissionGate>();
                var source = c.One<BossUnlockSceneConfig>();
                var barrier = (GameObject)Reference(gate, "_barrier");
                Check(Reference(gate, "_source"), Is.SameAs(source), "Comprobar Reference(gate, \"_source\")");
                Check(Integer(gate, "_permission"), Is.EqualTo((int)c.RequiredAbility), "Comprobar Integer(gate, \"_permission\")");
                Check(gate.isActiveAndEnabled && barrier && barrier != gate.gameObject, Is.True, "Comprobar gate.isActiveAndEnabled && barrier && barrier != gate.gameObject");
                Check(gate.transform.IsChildOf(barrier.transform), Is.False, "Comprobar gate.transform.IsChildOf(barrier.transform)");
                var solid = barrier.GetComponentsInChildren<Collider>(true).Single(col => !col.isTrigger);
                Check(solid.enabled && barrier.activeInHierarchy, Is.True, "Comprobar solid.enabled && barrier.activeInHierarchy");
                var obstacle = barrier.GetComponent<NavMeshObstacle>();
                Check(obstacle && obstacle.enabled && obstacle.carving, Is.True, "Comprobar obstacle && obstacle.enabled && obstacle.carving");
                var rules = c.Progression(false);
                source.Bind(rules);
                try
                {
                    // OpenScene no promete OnEnable. Reenlazar solo el observador, nunca los conductores.
                    RebindGate(gate);
                    Check(barrier.activeInHierarchy, Is.True, "RebindGate presenta la barrera con máscara heredada.");
                    var closed = new FloorRoute(c, c.Entrance, 21f);
                    Check(closed.Points.Any(p => p.z > 19f), Is.False,
                        "No se puede rodear el cierre para entrar en el segmento de la física aún bloqueada.");
                    // Sección entera pared a pared, cápsula real: también detecta huecos entre muestras de navegación.
                    for (float x = -12f + c.Player.radius; x <= 12f - c.Player.radius; x += .2f)
                        Check(c.SweepBlocked(new Vector3(x, 0, 16.5f), new Vector3(x, 0, 19.5f)), Is.True,
                            "Paso físico abierto en x=" + x);
                    var evidence = new SentinelNeutralized(c.Boss.Id, NeutralizationCause.Fall, 1);
                    Check(rules.AcceptNeutralization((LevelId)level, evidence, 58, 1), Is.True,
                        "El jefe 1002 acepta la evidencia ambiental de esta ejecución y época.");
                    PhysicsApi.SyncTransforms();
                    Check(barrier.activeSelf, Is.False, "La concesión del jefe desactiva la barrera física.");
                    var opened = new FloorRoute(c, c.Entrance, 22f);
                    Check(opened.Points.Any(p => p.z > 19f), Is.True,
                        "Ruta desde entrada cruza z=19 tras conceder " + c.RequiredAbility + "; " + opened.Summary);
                    rules.Restore(2, c.InheritedMask);
                    Check(barrier.activeSelf, Is.True, "Restaurar el estado anterior vuelve a cerrar.");
                }
                finally { source.Bind(null); }
            });
        }

        [TestCase(2), TestCase(3)]
        public void EncuentroObligatorio_ReceptorExigeLaCombinacion_YTieneCuerpoCompatibleYAccesoDesdeEntrada(int level)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                c.OpenBossGate();
                var magnetic = c.One<MagnetismSceneConfig>();
                Check(magnetic.IsConfigured, Is.True, "Comprobar magnetic.IsConfigured");
                Check(magnetic.CaptureRequiresAlteredGravity, Is.EqualTo(level == 2), "N2-R1 exige gravedad vigente.");
                Check(magnetic.CaptureRequiresWind, Is.EqualTo(level == 3), "C3 exige viento vigente.");
                Check(magnetic.LatchAccessUntilMissionRestart, Is.EqualTo(level == 3), "Comprobar magnetic.LatchAccessUntilMissionRestart");
                var panel = (Transform)Reference(magnetic.Mechanism, "_panel");
                Check(panel.GetComponentsInChildren<Collider>().Any(c.Solid), Is.True, "Comprobar panel.GetComponentsInChildren<Collider>().Any(c.Solid)");
                Check(panel.position.z, Is.GreaterThan(magnetic.Anchor.transform.position.z), "Comprobar panel.position.z");
                var route = new FloorRoute(c, c.Entrance, 37.5f);
                Check(route.CanAim(magnetic.Anchor.transform, magnetic.Data.Settings.Range, false), Is.True,
                    "Acceso al banco desde entrada después del jefe, sin atravesar G.");
                ManipulableBody[] candidates = magnetic.OfflineBodies.Select(b => b.GetComponent<ManipulableBody>())
                    .Where(b => b.transform.position.z < panel.position.z && b.GetComponent<Rigidbody>().isKinematic == false).ToArray();
                var gravity = (AbilityData)Reference(c.Targets, "_gravityAbility");
                if (level == 2)
                    candidates = candidates.Where(b => (b.Capabilities & ManipulationCapabilities.Gravity) != 0
                        && b.GetComponent<Rigidbody>().mass <= gravity.MaxMass).ToArray();
                else
                {
                    var wind = c.One<WindSceneConfig>();
                    Check(wind.IsConfigured && magnetic.WindCaptureData.IsValid, Is.True, "Comprobar wind.IsConfigured && magnetic.WindCaptureData.IsValid");
                    candidates = candidates.Where(b => wind.OfflineBodies.Contains(b.GetComponent<WindBody>())
                        && b.GetComponent<Rigidbody>().mass <= wind.Data.Settings.MaxMass).ToArray();
                    Check(c.One<MissionDirector>().Milestones.Single(m => m.Id == new ObjectiveId(1)).Source,
                        Is.EqualTo(magnetic.SourceId), "Comprobar c.One<MissionDirector>().Milestones.Single(m => m.Id == new ObjectiveId(1)).Source");
                    Check(References(c.One<MissionDirector>(), "_milestoneSources"), Does.Contain(magnetic), "Comprobar References(c.One<MissionDirector>(), \"_milestoneSources\")");
                }
                Check(candidates.Any(b => route.CanAim(b.transform, level == 2 ? gravity.Range : c.One<WindSceneConfig>().Data.Settings.Range)
                    && MagnetismPoseSafety.IsFree(b.transform, magnetic.Anchor.transform.position, b.transform.rotation)),
                    Is.True, "La misma pieza válida es seleccionable desde suelo conectado y cabe en el receptor antes de G.");
            });
        }

        [Test]
        public void Nexus_F1_PlacasSensoresPiezasYConductoresCoinciden_YAmbasBahiasSonAccesibles()
        {
            WithScene(3, c =>
            {
                c.ActivateOffline(); c.OpenBossGate();
                c.One<MagnetismSceneConfig>().Mechanism.Present(true); PhysicsApi.SyncTransforms();
                var encounter = c.One<NexusEncounter>(); var bridge = c.One<NexusPhysicsBridge>(); var actuator = c.One<NexusActuator>();
                Check(encounter.IsConfigured && bridge.IsConfigured && actuator.IsConfigured, Is.True, "Comprobar encounter.IsConfigured && bridge.IsConfigured && actuator.IsConfigured");
                c.Common(encounter); c.Common(bridge); c.Common(actuator);
                var offline = c.Type("Fracture.Offline.OfflineNexusComposition");
                Check(Reference(offline, "_encounter"), Is.SameAs(encounter), "Comprobar Reference(offline, \"_encounter\")");
                Check(Reference(offline, "_bridge"), Is.SameAs(bridge), "Comprobar Reference(offline, \"_bridge\")");
                Check(Reference(offline, "_actuator"), Is.SameAs(actuator), "Comprobar Reference(offline, \"_actuator\")");
                var s2 = (SentinelController)Reference(offline, "_s2");
                Check(Array.IndexOf(References(c.Layout, "_sentinelTemplates"), s2) + 1, Is.EqualTo(encounter.Data.Settings.S2CatalogId), "Comprobar Array.IndexOf(References(c.Layout, \"_sentinelTemplates\"), s2) + 1");
                Check(c.MissionPrefab.GetComponents<MonoBehaviour>().Any(m => m && m.enabled
                    && m.GetType().FullName == "Fracture.Networking.FusionAdapter.NetNexusWorld"), Is.True, "Comprobar c.MissionPrefab.GetComponents<MonoBehaviour>().Any(m => m && m.enabled && m.GetType().FullName == \"Fracture.Networking.FusionAdapter.NetNexusWorld\")");
                Check(Reference(c.One<CampaignSaveSceneConfig>(), "_nexusSource"), Is.SameAs(encounter), "Comprobar Reference(c.One<CampaignSaveSceneConfig>(), \"_nexusSource\")");
                Check(References(c.One<MissionDirector>(), "_milestoneSources"), Does.Contain(encounter), "Comprobar References(c.One<MissionDirector>(), \"_milestoneSources\")");
                var milestones = c.One<MissionDirector>().Milestones;
                Check(milestones.Single(m => m.Id == encounter.Data.Cooling).Dependency, Is.EqualTo(encounter.Data.Access), "Comprobar milestones.Single(m => m.Id == encounter.Data.Cooling).Dependency");
                Check(milestones.Single(m => m.Id == encounter.Data.Stopped).Dependency, Is.EqualTo(encounter.Data.Cooling), "Comprobar milestones.Single(m => m.Id == encounter.Data.Stopped).Dependency");
                var route = new FloorRoute(c, c.Entrance, 52f);
                var pieces = c.One<WindSceneConfig>().OfflineBodies.Where(b => b.GetComponent<Rigidbody>().mass >= encounter.Data.Settings.MinimumMass
                    && b.GetComponent<Rigidbody>().mass <= c.One<WindSceneConfig>().Data.Settings.MaxMass
                    && b.transform.position.z > 38f).ToArray();
                var reachable = pieces.Where(b => route.CanAim(b.transform, c.One<WindSceneConfig>().Data.Settings.Range)).ToArray();
                Check(reachable.Length, Is.GreaterThanOrEqualTo(2), "Dos piezas distintas para las dos rejillas. "
                    + "Elegibles=" + string.Join(",", pieces.Select(b => PathOf(b) + "@" + b.transform.position
                        + " masa=" + b.GetComponent<Rigidbody>().mass)) + "; seleccionables=" + reachable.Length);
                foreach (var plate in new[] { bridge.WestPlate, bridge.EastPlate })
                {
                    AssertSensor(plate, bridge, plate == bridge.WestPlate ? NexusContactKind.WestPlate : NexusContactKind.EastPlate);
                    Check(route.Points.Any(p => Horizontal(p, plate.bounds.center) < 3f), Is.True, plate.name + ": bahía accesible.");
                }
                foreach (string field in new[] { "_westShutterSweep", "_eastShutterSweep", "_screenSweep", "_gateCrossing" })
                {
                    var volume = (BoxCollider)Reference(bridge, field);
                    Check(volume.enabled && volume.isTrigger && volume.gameObject.activeInHierarchy, Is.True, field);
                }
            });
        }

        [Test]
        public void Nexus_F2_BandaDosImpactosYGravedadEmpujeDisponibles_ContrapesoFueraDelCatalogo()
        {
            WithScene(3, c =>
            {
                c.ActivateOffline(); c.OpenBossGate();
                c.One<MagnetismSceneConfig>().Mechanism.Present(true);
                var encounter = c.One<NexusEncounter>(); var bridge = c.One<NexusPhysicsBridge>(); var actuator = c.One<NexusActuator>();
                NexusSettings settings = encounter.Data.Settings;
                Check(settings.RequiredImpacts, Is.EqualTo(2), "Comprobar settings.RequiredImpacts");
                Check(bridge.Counterweight.GetComponent<ManipulableBody>(), Is.Null, "Comprobar bridge.Counterweight.GetComponent<ManipulableBody>()");
                Check(bridge.Counterweight.GetComponent<WindBody>(), Is.Null, "Comprobar bridge.Counterweight.GetComponent<WindBody>()");
                Check(bridge.Counterweight.GetComponent<MagnetismBody>(), Is.Null, "Comprobar bridge.Counterweight.GetComponent<MagnetismBody>()");
                Check(References(c.Layout, "_bodyTemplates").Any(b => b.gameObject == bridge.Counterweight.gameObject), Is.False, "Comprobar References(c.Layout, \"_bodyTemplates\").Any(b => b.gameObject == bridge.Counterweight.gameObject)");
                var band = c.All<NexusContactSensor>().Single(s => s.Kind == NexusContactKind.Band);
                AssertSensor(band.Surface, bridge, NexusContactKind.Band);
                Check(band.Surface.bounds.min.y, Is.LessThanOrEqualTo(settings.BandMinimum + .01f), "Comprobar band.Surface.bounds.min.y");
                Check(band.Surface.bounds.max.y, Is.GreaterThanOrEqualTo(settings.BandMaximum - .01f), "Comprobar band.Surface.bounds.max.y");
                // Abrir el blindaje/compuertas con el actuador real; estado sintético, no certifica el cambio de fase.
                actuator.Initialize(settings);
                actuator.Apply(new NexusSnapshot { Phase = NexusPhase.F2, Shield = false,
                    WestShutter = NexusShutter.Open, EastShutter = NexusShutter.Open,
                    CounterweightPosition = settings.CounterweightRest }, .02f, false);
                PhysicsApi.SyncTransforms();
                var route = new FloorRoute(c, c.Entrance, 52f);
                Check(route.CanAim(band.transform, 10f), Is.True, "Banda expuesta visible desde suelo conectado.");
                var push = (AbilityData)Reference(c.Targets, "_ability");
                var gravity = (AbilityData)Reference(c.Targets, "_gravityAbility");
                Check(gravity.GravityFactor, Is.LessThan(0), "Comprobar gravity.GravityFactor");
                Check(c.One<WindSceneConfig>().OfflineBodies.Count(w =>
                {
                    var b = w.Manipulable; var rb = b.GetComponent<Rigidbody>();
                    return rb.mass >= settings.MinimumMass && rb.mass <= Mathf.Min(push.MaxMass, gravity.MaxMass)
                        && (b.Capabilities & (ManipulationCapabilities.Push | ManipulationCapabilities.Gravity))
                            == (ManipulationCapabilities.Push | ManipulationCapabilities.Gravity)
                        && Mathf.Min(push.MaxSpeed, push.Impulse / rb.mass) >= settings.MinimumImpactSpeed
                        && b.transform.position.z > 38f && route.CanAim(b.transform, gravity.Range);
                }), Is.GreaterThanOrEqualTo(2), "Dos piezas de F2 con masa, velocidad nominal y físicas heredadas compatibles.");
            });
        }

        // Costes base B2, sin descuentos ni premios. Se permite esperar entre grupos indivisibles.
        [TestCase(2, 0), TestCase(2, 1), TestCase(3, 0), TestCase(3, 1), TestCase(3, 2), TestCase(3, 3)]
        public void Energia_PresupuestoAcumuladoYRecargaAlcanzableAntesDeCadaEncuentro(int level, int encounter)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                if (encounter > 0) c.OpenBossGate();
                if (encounter > 1) c.One<MagnetismSceneConfig>().Mechanism.Present(true);
                PhysicsApi.SyncTransforms();
                var config = c.One<EnergySceneConfig>(); EnergySettings s = config.Settings;
                AssertEnergyTable(s);
                float end = encounter == 0 ? 17.5f : encounter == 1 ? 37.5f
                    : ((BoxCollider)Reference(c.One<NexusPhysicsBridge>(), "_gateCrossing")).bounds.min.z - .05f;
                var route = new FloorRoute(c, c.Entrance, end);
                EnergyPickup[] pickups = config.CapturePickups();
                var rows = config.Catalog.Capture();
                var available = pickups.Where(p => rows.Single(r => r.Id == p.ActionTargetId).ReleasedBy.IsValid == false
                    && EnergyPickupRules.IsAvailable(rows, default, p.ActionTargetId)
                    && route.CanAim(((GameObject)Reference(p, "_visible")).transform, 2.5f)).ToArray();
                float cost = 0;
                for (int e = 0; e <= encounter; ++e) foreach (var ability in Actions(level, e)) cost += Cost(s, ability);
                TestContext.WriteLine("N" + level + "/" + encounter + ": " + string.Join(",", available.Select(p => p.name))
                    + " = " + available.Length * s.Capsule + "; coste base acumulado " + cost);
                Check(available, Is.Not.Empty, "Existe recarga seleccionable antes del encuentro incluso con energía cero.");
                AssertPrefixBudget(c, s, level, encounter, available.Length);
                Check(Actions(level, encounter).Sum(a => Cost(s, a)), Is.LessThanOrEqualTo(s.Capacity), "Comprobar Actions(level, encounter).Sum(a => Cost(s, a))");
            });
        }

        [TestCase(2, 0), TestCase(2, 1), TestCase(3, 0), TestCase(3, 1), TestCase(3, 2), TestCase(3, 3)]
        public void Energia_ConTodasLasCapsulasGastadasLaRegeneracionPermiteCadaAccionObligatoria(int level, int encounter)
        {
            WithScene(level, c =>
            {
                EnergySettings s = c.One<EnergySceneConfig>().Settings;
                AssertEnergyTable(s);
                var energy = new EnergyRules(new PlayerId(1), 1, s, 0);
                energy.Observe(1, true);
                var scope = new CampaignRuntimePorts(c.Profile, 58);
                scope.BindPermissions(c.Progression(encounter > 0));
                try
                {
                    var catalog = c.One<EnergySceneConfig>().Catalog.Capture().OrderBy(r => r.Id.Value).ToArray();
                    ulong broken = 0, collected = 0;
                    for (int i = 0; i < catalog.Length; ++i)
                        if (catalog[i].Kind == EnergyObjectKind.Breakable) broken |= 1UL << i; else collected |= 1UL << i;
                    var world = new EnergyPickupRules(scope, s, catalog, new EnergyWorldSnapshot(1, broken, collected));
                    Check(catalog.Where(r => r.Kind == EnergyObjectKind.Capsule)
                        .Any(r => EnergyPickupRules.IsAvailable(catalog, world.Snapshot, r.Id)), Is.False, "Comprobar catalog.Where(r => r.Kind == EnergyObjectKind.Capsule) .Any(r => EnergyPickupRules.IsAvailable(catalog, world.Snapshot, r.Id))");
                    var budget = new AbilityEconomyRules(scope, s) { CostResolver = new BaseCosts() };
                    budget.Register(energy); scope.BindBudget(budget);
                    double now = 0; ulong sequence = 0;
                    foreach (AbilityKind[] group in ActionGroups(level, encounter))
                    {
                        // Restauración a cero representa gastos/fallos anteriores, sin rellenar recursos.
                        energy.Restore(0, s.Delay, now);
                        var denied = scope.Context(new CommandId(energy.Player, ++sequence, 1));
                        Check(budget.TryReserve(denied, group[0], out _), Is.False, "Comprobar budget.TryReserve(denied, group[0], out _)");
                        var free = scope.Context(new CommandId(energy.Player, ++sequence, 1));
                        Check(budget.TryReserve(free, AbilityKind.BaseShot, out var baseShot), Is.True, "Comprobar budget.TryReserve(free, AbilityKind.BaseShot, out var baseShot)");
                        budget.Commit(baseShot);
                        energy.Advance(now, true);
                        now += s.Delay + s.Ceiling / s.Rate;
                        energy.Advance(now, true); budget.SetTime(now);
                        Check(energy.Available, Is.EqualTo((float)s.Ceiling).Within(.001f), "Comprobar energy.Available");
                        foreach (AbilityKind ability in group)
                        {
                            var action = scope.Context(new CommandId(energy.Player, ++sequence, 1));
                            float before = energy.Available;
                            Check(budget.TryReserve(action, ability, out var reservation), Is.True, "Acción obligatoria recuperable: " + ability);
                            budget.Commit(reservation);
                            Check(energy.Available, Is.EqualTo(before - Cost(s, ability)).Within(.001f), "Comprobar energy.Available");
                        }
                    }
                }
                finally { scope.Close(); }
            });
        }

        [TestCase(2, 0), TestCase(2, 1), TestCase(3, 0), TestCase(3, 1)]
        public void Estacion_DatosFirmadosTresPosesYSegmentoCoinciden(int level, int index)
        {
            WithScene(level, c =>
            {
                var save = c.One<CampaignSaveSceneConfig>();
                Assert.DoesNotThrow(() => save.Validate(c.Profile), "Save.Validate; " + c.Diagnostic);
                Check(save.Stations, Is.EquivalentTo(c.All<SaveStation>()), "Comprobar save.Stations");
                Check(save.Level, Is.EqualTo((LevelId)level), "Comprobar save.Level");
                Check(save.Transient, Is.SameAs(c.One<GrenadeSceneConfig>()), "Comprobar save.Transient");
                var station = save.Stations[index]; c.Common(station); c.Common(save);
                ulong id = (ulong)(58400 + level * 10 + index);
                Check(station.Data, Is.SameAs(Load<SaveStationData>("Assets/_SO/D058/B4/SaveStationData_N" + level + "_S" + index + "_D058.asset")), "Comprobar station.Data");
                Check(station.Data.StationId, Is.EqualTo(id), "Comprobar station.Data.StationId");
                Check(station.Data.HoldSeconds, Is.EqualTo(1f), "Comprobar station.Data.HoldSeconds");
                Check(station.Data.Range, Is.EqualTo(2.5f), "Comprobar station.Data.Range");
                Check(station.isActiveAndEnabled, Is.True, "Comprobar station.isActiveAndEnabled");
                var profile = station.Data.Capture();
                Check(profile.PlayerPoseIds, Is.EqualTo(Enumerable.Range(1, 3).Select(i => id * 10 + (ulong)i)), "Comprobar profile.PlayerPoseIds");
                Check(profile.IsLevelStart, Is.EqualTo(index == 0), "Comprobar profile.IsLevelStart");
                var poses = save.CapturePlayerPoses(id);
                for (int i = 0; i < 3; ++i)
                {
                    Check(Vector3.Distance(poses[i].position, station.Data.RestoreProfile.PlayerPositions[i]), Is.LessThan(.001f), "Comprobar Vector3.Distance(poses[i].position, station.Data.RestoreProfile.PlayerPositions[i])");
                    Check(Quaternion.Angle(poses[i].rotation, Quaternion.Euler(0, station.Data.RestoreProfile.PlayerYaw[i], 0)), Is.LessThan(.1f), "Comprobar Quaternion.Angle(poses[i].rotation, Quaternion.Euler(0, station.Data.RestoreProfile.PlayerYaw[i], 0))");
                    Check(c.One<GrenadeSceneConfig>().SegmentAt(poses[i].position), Is.EqualTo(index + 1), "Comprobar c.One<GrenadeSceneConfig>().SegmentAt(poses[i].position)");
                }
            });
        }

        [TestCase(2, 0), TestCase(2, 1), TestCase(3, 0), TestCase(3, 1)]
        public void Estacion_PosesSobreSueloFueraDeSolidos_YTerminalAlcanzable(int level, int index)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                if (index == 1) c.OpenBossGate();
                var station = c.One<CampaignSaveSceneConfig>().Stations[index];
                Pose[] poses = c.One<CampaignSaveSceneConfig>().CapturePlayerPoses(station.Data.StationId);
                foreach (Pose pose in poses)
                {
                    Check(c.One<GrenadeSceneConfig>().PlayableBounds.Contains(pose.position), Is.True, "Comprobar c.One<GrenadeSceneConfig>().PlayableBounds.Contains(pose.position)");
                    Check(c.Grounded(pose.position), Is.True, station.name + ": apoyo real en pies " + pose.position);
                    Check(c.Occupants(pose.position, true).Select(PathOf), Is.Empty, station.name + ": cápsula de restauración libre.");
                }
                for (int i = 0; i < poses.Length; ++i)
                    for (int j = i + 1; j < poses.Length; ++j)
                        Check(Horizontal(poses[i].position, poses[j].position), Is.GreaterThanOrEqualTo(1.1f), "Comprobar Horizontal(poses[i].position, poses[j].position)");
                Check(new FloorRoute(c, c.Entrance, index == 0 ? 17.5f : 37.5f)
                    .CanAim(station.transform, station.Data.Range), Is.True, "Terminal alcanzable por E desde entrada.");
            });
        }

        [TestCase(2), TestCase(3)]
        public void SafeRestore_CensosDeEnemigosRecargasYObjetivosCorrespondenALaEscena(int level)
        {
            WithScene(level, c =>
            {
                var save = c.One<CampaignSaveSceneConfig>(); var energy = c.One<EnergySceneConfig>();
                c.Common(energy);
                Check(save.Mission, Is.SameAs(c.One<MissionDirector>()), "Comprobar save.Mission");
                Check(Reference(c.Driver, "_mission"), Is.SameAs(save.Mission), "Comprobar Reference(c.Driver, \"_mission\")");
                Check(Reference(c.Type("Fracture.Networking.FusionAdapter.NetMissionWorld"), "_director"), Is.SameAs(save.Mission), "Comprobar Reference(c.Type(\"Fracture.Networking.FusionAdapter.NetMissionWorld\"), \"_director\")");
                using (var serialized = new SerializedObject(save))
                {
                    var ids = serialized.FindProperty("_enemyIds");
                    Check(Enumerable.Range(0, ids.arraySize).Select(i => ids.GetArrayElementAtIndex(i).ulongValue),
                        Is.EquivalentTo(c.All<SentinelController>().Select(s => s.Id.Value)), "Comprobar Enumerable.Range(0, ids.arraySize).Select(i => ids.GetArrayElementAtIndex(i).ulongValue)");
                }
                var rows = energy.Catalog.Capture();
                Check(energy.Catalog.Level, Is.EqualTo((LevelId)level), "Comprobar energy.Catalog.Level");
                Check(energy.CapturePickups(), Is.EquivalentTo(c.All<EnergyPickup>()), "Comprobar energy.CapturePickups()");
                var props = BreakableSceneConfig.CaptureFor(c.Scene, rows.Where(r => r.Kind == EnergyObjectKind.Breakable).Select(r => r.Id).ToArray());
                Check(props, Is.EquivalentTo(c.All<BreakableProp>()), "Comprobar props");
                foreach (var station in save.Stations)
                {
                    var p = station.Data.Capture();
                    Check(p.EnemyIds, Is.EquivalentTo(c.All<SentinelController>().Select(s => s.Id.Value)), "Comprobar p.EnemyIds");
                    Check(p.CapsuleIds, Is.EquivalentTo(rows.Where(r => r.Kind == EnergyObjectKind.Capsule).Select(r => r.Id.Value)), "Comprobar p.CapsuleIds");
                    Check(p.BreakableIds, Is.EquivalentTo(props.Select(b => b.CatalogId.Value)), "Comprobar p.BreakableIds");
                    if (level == 3)
                    {
                        Check(p.Objectives, Is.Empty, "Restaurar N3 repite C3 y las dos fases de NEXUS.");
                        Check(p.Mechanisms, Is.Empty, "C3 no se conserva como captura independiente.");
                    }
                    else Check(p.Objectives.Select(o => o.Id), Is.SubsetOf(new ulong[] { 1, 2 }), "Comprobar p.Objectives.Select(o => o.Id)");
                }
            });
        }

        [TestCase(2), TestCase(3)]
        public void SafeRestore_RecompensasIncluyenATodosLosActoresQueAmbosConductoresPremian(int level)
        {
            WithScene(level, c =>
            {
                foreach (var station in c.One<CampaignSaveSceneConfig>().Stations)
                    Check(station.Data.Capture().RewardIds,
                        Is.EquivalentTo(c.All<SentinelController>().Select(s => s.Id.Value)), station.name);
            });
        }

        [Test]
        public void SafeRestore_N2_CadaCapturaFirmadaResuelveUnCuerpoReal_YUnaPoseLibreDelReceptor()
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                var config = c.One<MagnetismSceneConfig>(); var binding = c.One<MagnetismSaveBinding>();
                Check(Reference(binding, "_capturedPose"), Is.SameAs(config.Anchor.transform), "Comprobar Reference(binding, \"_capturedPose\")");
                Check(References(c.One<CampaignSaveSceneConfig>(), "_mechanisms"), Does.Contain(binding), "Comprobar References(c.One<CampaignSaveSceneConfig>(), \"_mechanisms\")");
                using var registry = c.RegisterBodies();
                using var simulation = new MagnetismSimulation(config);
                foreach (var body in config.OfflineBodies) simulation.Register(checked((int)body.Id.Value), body);
                binding.Bind(simulation, b => b);
                using var serialized = new SerializedObject(binding);
                var items = serialized.FindProperty("_items");
                var itemIds = new List<ulong>();
                for (int i = 0; i < items.arraySize; ++i)
                {
                    var item = items.GetArrayElementAtIndex(i);
                    ulong id = item.FindPropertyRelative("Id").ulongValue;
                    var template = (MagnetismBody)item.FindPropertyRelative("Template").objectReferenceValue;
                    Check(config.OfflineBodies, Does.Contain(template), "Comprobar config.OfflineBodies");
                    Check(References(c.Layout, "_bodyTemplates"), Does.Contain(template.GetComponent<ManipulableBody>()), "Comprobar References(c.Layout, \"_bodyTemplates\")");
                    Check(itemIds.Contains(id), Is.False, "Comprobar itemIds.Contains(id)"); itemIds.Add(id);
                }
                foreach (var station in c.One<CampaignSaveSceneConfig>().Stations)
                {
                    var p = station.Data.Capture();
                    var states = p.Mechanisms.Concat(p.AlternativeMechanisms)
                        .Concat(p.Objectives.SelectMany(o => o.Mechanisms.Concat(o.AlternativeMechanisms))).ToArray();
                    Check(states, Is.Not.Empty, "N2 conserva el receptor capturado, independientemente de los estabilizadores.");
                    foreach (var state in states)
                    {
                        Check(state.Id, Is.EqualTo(binding.PersistentMechanismId), "Comprobar state.Id");
                        Check(itemIds, Does.Contain(state.ItemId), "Comprobar itemIds");
                        Check(state.Polarity, Is.EqualTo(-(int)config.Anchor.Polarity), "Comprobar state.Polarity");
                        if (state.ItemId != 584254UL) // Caja_Grande: regresión geométrica aislada abajo.
                            Check(binding.CanRestore(state), Is.True, "Cuerpo/pose canónica no restaurable: " + state.ItemId);
                    }
                    foreach (var pose in station.Data.RestoreProfile.MechanismPoses)
                        Check(binding.MatchesPose(pose.Pose, pose.Position, pose.Euler), Is.True, "Comprobar binding.MatchesPose(pose.Pose, pose.Position, pose.Euler)");
                }
            });
        }

        [Test]
        public void SafeRestore_N2_TodasLasPlantillasMagneticasTienenIdentidadPersistente()
        {
            WithScene(2, c =>
            {
                using var serialized = new SerializedObject(c.One<MagnetismSaveBinding>());
                var items = serialized.FindProperty("_items");
                Check(Enumerable.Range(0, items.arraySize).Select(i => items.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("Template").objectReferenceValue), Is.EquivalentTo(c.One<MagnetismSceneConfig>().OfflineBodies),
                    "B4 asigna identidad estable a cada plantilla magnética; actualizar también las alternativas de ambos SafeRestore N2.");
            });
        }

        [Test]
        public void SafeRestore_N2_CajaGrandeCapturadaDebeCaberConLosDemasCuerposCanonicos()
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                var config = c.One<MagnetismSceneConfig>(); var binding = c.One<MagnetismSaveBinding>();
                using var registry = c.RegisterBodies();
                using var simulation = new MagnetismSimulation(config);
                foreach (var body in config.OfflineBodies) simulation.Register(checked((int)body.Id.Value), body);
                binding.Bind(simulation, b => b);
                foreach (var station in c.One<CampaignSaveSceneConfig>().Stations)
                {
                    var state = station.Data.Capture().AlternativeMechanisms.Single(m => m.ItemId == 584254UL);
                    Check(binding.CanRestore(state), Is.True, "Caja_Grande debe restaurarse sin mover otras cajas ni ignorar sólidos.");
                }
            });
        }

        private static IEnumerable<AbilityKind[]> ActionGroups(int level, int encounter)
        {
            if (encounter == 0) yield return new[] { AbilityKind.Push }; // impacto de pieza o caída ambiental
            else if (encounter == 1) yield return level == 2 ? new[] { AbilityKind.Gravity, AbilityKind.Magnetism }
                : new[] { AbilityKind.Magnetism, AbilityKind.Wind };
            else for (int i = 0; i < 2; ++i) yield return encounter == 2 ? new[] { AbilityKind.Push }
                : new[] { AbilityKind.Gravity, AbilityKind.Push }; // dos rejillas / dos impactos de F2
        }
        private static AbilityKind[] Actions(int level, int encounter) => ActionGroups(level, encounter).SelectMany(g => g).ToArray();
        private static void AssertPrefixBudget(Context c, EnergySettings s, int level, int encounter, int capsules)
        {
            var energy = new EnergyRules(new PlayerId(1), 1, s);
            energy.Observe(1, true); energy.Advance(0, true);
            var scope = new CampaignRuntimePorts(c.Profile, 58);
            scope.BindPermissions(c.Progression(encounter > 0));
            try
            {
                var budget = new AbilityEconomyRules(scope, s) { CostResolver = new BaseCosts() };
                budget.Register(energy); scope.BindBudget(budget);
                double now = 0; ulong sequence = 0; int used = 0; float regenerated = 0, spent = 0;
                for (int e = 0; e <= encounter; ++e)
                {
                    // Stock nominal del prefijo: una cápsula una sola vez, sin desbordar capacidad.
                    // Se recoge entre encuentros; nunca entre las dos acciones de una combinación/impacto.
                    while (used < capsules && energy.Available + s.Capsule <= s.Capacity)
                    { Check(energy.Add(s.Capsule), Is.True, "Añadir cápsula nominal " + used); ++used; }
                    foreach (var group in ActionGroups(level, e))
                    {
                        float needed = group.Sum(a => Cost(s, a));
                        if (energy.Available < needed)
                        {
                            Check(needed, Is.LessThanOrEqualTo((float)s.Ceiling),
                                "El grupo completo debe caber en el techo regenerable: " + string.Join("+", group));
                            float before = energy.Available;
                            // Finish fija regeneración en último gasto + Delay. No hay Restore ni energía ficticia.
                            now += s.Delay + (needed - before) / s.Rate + .001;
                            energy.Advance(now, true); budget.SetTime(now);
                            regenerated += energy.Available - before;
                        }
                        foreach (var ability in group)
                        {
                            var action = scope.Context(new CommandId(energy.Player, ++sequence, 1));
                            Check(budget.TryReserve(action, ability, out var reservation), Is.True,
                                "Prefijo N" + level + "/" + e + ": " + ability + "; energía=" + energy.Available
                                + "; espera=" + now + "; cápsulas=" + used + "; regenerada=" + regenerated);
                            budget.Commit(reservation); spent += Cost(s, ability);
                        }
                    }
                }
                Check(s.Initial + used * s.Capsule + regenerated - spent,
                    Is.EqualTo(energy.Available).Within(.001f), "Balance acumulado, sin contar dos veces stock ni regeneración.");
                TestContext.WriteLine("Prefijo: inicial=" + s.Initial + "; cápsulas usadas=" + used
                    + "; regenerada=" + regenerated + "; espera nominal=" + now + "; gastada=" + spent
                    + "; restante=" + energy.Available);
            }
            finally { scope.Close(); }
        }
        // El arma básica paga la tabla B2 completa. No se presuponen descuentos ni inventario especializado.
        private sealed class BaseCosts : IAbilityCostResolver
        {
            public bool TryCost(in CampaignActionContext context, AbilityKind ability, float baseCost, out float cost)
            { cost = baseCost; return true; }
        }
        private static float Cost(EnergySettings s, AbilityKind a) { Check(s.TryCost(a, out float cost), Is.True, "Comprobar s.TryCost(a, out float cost)"); return cost; }
        private static void AssertEnergyTable(EnergySettings s)
        {
            Check(new[] { s.Capacity, s.Initial, s.Push, s.Gravity, s.Magnetism, s.Wind, s.Capsule, s.Neutralization },
                Is.EqualTo(new[] { 100f, 100f, 10f, 20f, 15f, 25f, 25f, 20f }), "Comprobar new[] { s.Capacity, s.Initial, s.Push, s.Gravity, s.Magnetism, s.Wind, s.Capsule, s.Neutralization }");
            Check(new[] { s.Delay, s.Rate, s.Ceiling }, Is.EqualTo(new[] { 8d, .125d, 40d }), "Comprobar new[] { s.Delay, s.Rate, s.Ceiling }");
        }
        private static void AssertSensor(Collider surface, NexusPhysicsBridge bridge, NexusContactKind kind)
        {
            var sensor = surface.GetComponent<NexusContactSensor>();
            Check(sensor && sensor.isActiveAndEnabled && surface.enabled && !surface.isTrigger, Is.True, "Comprobar sensor && sensor.isActiveAndEnabled && surface.enabled && !surface.isTrigger");
            Check(sensor.Kind, Is.EqualTo(kind), "Comprobar sensor.Kind");
            Check(Reference(sensor, "_bridge"), Is.SameAs(bridge), "Comprobar Reference(sensor, \"_bridge\")");
        }

        private static bool NominalImpact(Context c, FloorRoute route, AbilityData push)
        {
            Transform[] patrol = c.Boss.CapturePatrolPoints();
            foreach (var body in References(c.Layout, "_bodyTemplates").Cast<ManipulableBody>())
            {
                var rb = body.GetComponent<Rigidbody>(); var collider = body.GetComponent<BoxCollider>();
                if (!collider || rb.isKinematic || body.transform.position.z >= 18
                    || (body.Capabilities & ManipulationCapabilities.Push) == 0 || rb.mass > push.MaxMass
                    || !SentinelImpactRules.IsNeutralizingImpact(rb.mass, Mathf.Min(push.MaxSpeed, push.Impulse / rb.mass), c.Boss.Data)
                    || !route.CanAim(body.transform, push.Range)) continue;
                for (int i = 0; i < patrol.Length; ++i)
                    for (int k = 0; k <= 20; ++k)
                    {
                        Vector3 target = Vector3.Lerp(patrol[i].position, patrol[(i + 1) % patrol.Length].position, k / 20f);
                        Bounds b = collider.bounds;
                        float bossHeight = c.Boss.GetComponentsInChildren<Collider>().Where(col => !col.isTrigger)
                            .Max(col => col.bounds.max.y) - c.Boss.transform.position.y;
                        if (b.min.y >= target.y + bossHeight || b.max.y <= target.y) continue;
                        target.y = b.center.y; Vector3 delta = target - b.center;
                        if (delta.magnitude < .2f || delta.magnitude > push.Range) continue;
                        var blockers = PhysicsApi.BoxCastAll(b.center, b.extents * .98f, delta.normalized, Quaternion.identity,
                            delta.magnitude, ~0, QueryTriggerInteraction.Ignore).Where(h => c.Solid(h.collider)
                            && h.collider.attachedRigidbody != rb && !h.collider.GetComponentInParent<SentinelController>()
                            && !h.collider.GetComponentInParent<CharacterController>()).ToArray();
                        if (blockers.Length != 0) continue;
                        TestContext.WriteLine(c.Boss.name + ": " + body.name + " -> patrulla " + target
                            + "; impulso nominal " + push.Impulse + " N.s. Pendiente de contacto real.");
                        return true;
                    }
            }
            return false;
        }

        private static bool ReachableFall(Context c, BoxCollider zone, Vector3 start, NavMeshQueryFilter filter, float radius)
        {
            Check(zone && zone.enabled && zone.isTrigger && zone.gameObject.activeInHierarchy, Is.True, "Comprobar zone && zone.enabled && zone.isTrigger && zone.gameObject.activeInHierarchy");
            Bounds b = zone.bounds; float inset = radius + .05f;
            if (b.max.y >= start.y) return false;
            for (float x = b.min.x + inset; x <= b.max.x - inset; x += .5f)
                for (float z = b.min.z + inset; z <= Mathf.Min(17f, b.max.z - inset); z += .5f)
                {
                    Vector3 fall = new Vector3(x, start.y + radius + .1f, z);
                    if (PhysicsApi.CheckSphere(fall, radius, c.One<GrenadeSceneConfig>().CollisionLayers, QueryTriggerInteraction.Ignore)
                        || PhysicsApi.SphereCast(fall, radius, Vector3.down, out _, start.y - b.center.y + radius,
                            c.One<GrenadeSceneConfig>().CollisionLayers, QueryTriggerInteraction.Ignore)) continue;
                    if (!NavMesh.SamplePosition(new Vector3(x, start.y, z), out var rim, radius * 2 + .75f, filter)
                        || Mathf.Abs(rim.position.y - start.y) > .2f || rim.position.z >= 17.5f || !HasPath(start, rim.position, filter)) continue;
                    Vector3 from = rim.position + Vector3.up * (radius + .1f), delta = fall - from;
                    if (PhysicsApi.SphereCast(from, radius, delta.normalized, out _, delta.magnitude,
                        c.One<GrenadeSceneConfig>().CollisionLayers, QueryTriggerInteraction.Ignore)) continue;
                    TestContext.WriteLine(c.Boss.name + ": borde " + rim.position + " -> caída " + fall + " en " + zone.name);
                    return true;
                }
            return false;
        }
        private static Vector3 Sample(Vector3 p, float range, NavMeshQueryFilter filter)
        { Check(NavMesh.SamplePosition(p, out var hit, range, filter), Is.True, "Fuera de NavMesh: " + p); return hit.position; }
        private static bool HasPath(Vector3 a, Vector3 b, NavMeshQueryFilter filter)
        { var path = new NavMeshPath(); return NavMesh.CalculatePath(a, b, filter, path) && path.status == NavMeshPathStatus.PathComplete; }

        // BFS de apoyos reales. Umbral_Aparicion mide 0,9 m en ambas escenas: exige salto (datos: 1,2 m).
        // Caminar, subir un escalón y saltar son aristas distintas, siempre con barrido y sin quitar sólidos.
        private sealed class FloorRoute
        {
            private const float Step = .5f;
            private readonly Context _c;
            public readonly List<Vector3> Points = new List<Vector3>();
            private int _jumps;
            private string _frontier = "sin arista rechazada";
            private float _frontierZ = float.NegativeInfinity;
            public string Summary => "ruta puntos=" + Points.Count + "; z máxima="
                + (Points.Count == 0 ? "vacía" : Points.Max(p => p.z).ToString("F3")) + "; saltos=" + _jumps
                + "; frontera=" + _frontier;
            public FloorRoute(Context c, Vector3 entrance, float maximumZ)
            {
                _c = c; c.Route = this; c.ClearFloorCache(); c.AimDiagnostic = "rayo: sin consulta";
                var seen = new HashSet<(int, int, int)>(); var queue = new Queue<Vector3>();
                var supports = new Dictionary<(int, int), Vector3[]>();
                (int, int, int) Key(Vector3 p) => (Mathf.RoundToInt(p.x / Step), Mathf.RoundToInt(p.z / Step), Mathf.RoundToInt(p.y * 100));
                Vector3[] At(int x, int z)
                {
                    if (Mathf.Abs(x * Step) > 12f - c.Player.radius || z * Step < 0 || z * Step > maximumZ)
                        return Array.Empty<Vector3>();
                    if (!supports.TryGetValue((x, z), out var poses))
                        supports[(x, z)] = poses = c.FloorPoints(x * Step, z * Step)
                            .Where(p => c.Grounded(p) && !c.Occupants(p).Any()).ToArray();
                    return poses;
                }
                var seed = At(Mathf.RoundToInt(entrance.x / Step), Mathf.RoundToInt(entrance.z / Step))
                    .OrderBy(p => Mathf.Abs(p.y - entrance.y)).ToArray();
                Check(seed.Length > 0 && Mathf.Abs(seed[0].y - entrance.y) < .1f
                    && !c.SweepBlocked(entrance, seed[0]), Is.True, "Entrada libre y apoyada: punto=" + entrance);
                seen.Add(Key(seed[0])); queue.Enqueue(seed[0]);
                while (queue.Count > 0)
                {
                    Vector3 from = queue.Dequeue(); var cell = Key(from); Points.Add(from);
                    foreach (var d in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        bool walked = false;
                        foreach (var to in At(cell.Item1 + d.Item1, cell.Item2 + d.Item2))
                        {
                            if (!Walk(from, to)) continue;
                            walked = true;
                            if (seen.Add(Key(to))) queue.Enqueue(to);
                        }
                        if (walked) continue;
                        // Solo buscar un salto donde falta una arista caminable. Alcance limitado por datos y aceleración.
                        for (int distance = 1; distance <= 6; ++distance)
                            foreach (var to in At(cell.Item1 + d.Item1 * distance, cell.Item2 + d.Item2 * distance))
                            {
                                if (seen.Contains(Key(to)) || !Jump(from, to)) continue;
                                seen.Add(Key(to)); queue.Enqueue(to); ++_jumps;
                            }
                        if (from.z > _frontierZ)
                        { _frontierZ = from.z; _frontier = "punto=" + from + "; " + c.SweepDiagnostic; }
                    }
                }
                TestContext.WriteLine(Summary);
            }
            private bool Walk(Vector3 from, Vector3 to)
            {
                if (Mathf.Abs(to.y - from.y) > _c.Movement.StepOffset + .005f) return false;
                Vector3 previous = from;
                for (int i = 1; i <= 5; ++i)
                {
                    Vector3 next = Vector3.Lerp(from, to, i / 5f);
                    var ground = _c.FloorPoints(next.x, next.z).Where(p => Mathf.Abs(p.y - previous.y)
                        <= _c.Movement.StepOffset + .005f).OrderBy(p => Mathf.Abs(p.y - next.y)).ToArray();
                    if (ground.Length == 0) return false;
                    next = ground[0];
                    if (!_c.Grounded(next) || _c.Occupants(next).Any()) return false;
                    // Subida/avance/bajada: modela stepOffset sin atravesar contrahuellas ni techos.
                    float top = Mathf.Max(previous.y, next.y);
                    Vector3 a = new Vector3(previous.x, top, previous.z), b = new Vector3(next.x, top, next.z);
                    if (_c.SweepBlocked(previous, a) || _c.SweepBlocked(a, b) || _c.SweepBlocked(b, next)) return false;
                    previous = next;
                }
                return Vector3.Distance(previous, to) < .02f;
            }
            private bool Jump(Vector3 from, Vector3 to)
            {
                var m = _c.Movement; float up = Mathf.Sqrt(-2 * m.Gravity * m.JumpHeight);
                float discriminant = up * up + 2 * m.Gravity * (to.y - from.y);
                if (discriminant < 0 || to.y < from.y - m.JumpHeight) return false;
                float time = (up + Mathf.Sqrt(discriminant)) / -m.Gravity, distance = Horizontal(from, to);
                // Movimiento horizontal desde reposo con la misma aceleración que PlayerMovementModel.
                float discriminantHorizontal = time * time - 2 * distance / m.Acceleration;
                if (discriminantHorizontal < 0) return false;
                float speed = m.Acceleration * (time - Mathf.Sqrt(discriminantHorizontal));
                if (speed > m.WalkSpeed || speed <= 0) return false;
                float accelerating = speed / m.Acceleration;
                Vector3 direction = to - from; direction.y = 0; direction.Normalize();
                Vector3 previous = from; int samples = Mathf.CeilToInt(Mathf.Max(time / .025f, distance / .1f));
                for (int i = 1; i <= samples; ++i)
                {
                    float t = time * i / samples;
                    float travel = t < accelerating ? .5f * m.Acceleration * t * t : speed * (t - accelerating / 2);
                    Vector3 next = from + direction * travel + Vector3.up * (up * t + .5f * m.Gravity * t * t);
                    if (_c.Occupants(next).Any() || _c.SweepBlocked(previous, next)) return false;
                    previous = next;
                }
                return Vector3.Distance(previous, to) < .01f;
            }
            public bool CanAim(Transform target, float range, bool firstSolid = true)
            {
                var colliders = target.GetComponentsInChildren<Collider>().Where(_c.Solid).ToArray();
                float best = float.PositiveInfinity; string diagnostic = "objetivo=" + PathOf(target) + "; sin puntos de ruta";
                foreach (var feet in Points.OrderBy(p => (p + Vector3.up * 1.6f - target.position).sqrMagnitude))
                {
                    Vector3 eye = feet + Vector3.up * 1.6f;
                    float nearest = colliders.Length == 0 ? Vector3.Distance(eye, target.position)
                        : colliders.Min(col => Vector3.Distance(eye, col.ClosestPoint(eye)));
                    if (nearest > range && nearest >= best) continue;
                    // Cara cercana + centro y puntos interiores: una pieza puede tapar su propio centro/bounds.
                    var points = colliders.SelectMany(col => new[] { col.ClosestPoint(eye), col.bounds.center }
                        .Concat(new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }
                            .Select(d => col.ClosestPoint(col.bounds.center + Vector3.Scale(col.bounds.extents, d) * .8f))));
                    if (colliders.Length == 0) points = new[] { target.position };
                    foreach (Vector3 point in points)
                    {
                        Vector3 delta = point - eye;
                        if (delta.sqrMagnitude < .000001f) continue;
                        var hits = PhysicsApi.RaycastAll(eye, delta.normalized, delta.magnitude + .05f, ~0, QueryTriggerInteraction.Ignore)
                            .Where(h => _c.Solid(h.collider) && !h.collider.GetComponentInParent<CharacterController>())
                            .OrderBy(h => h.distance).ToArray();
                        bool own = hits.Length > 0 && hits[0].collider.transform.IsChildOf(target);
                        float distance = hits.Length > 0 ? hits[0].distance : delta.magnitude;
                        bool visible = (own && distance <= range) || (!firstSolid && delta.magnitude <= range
                            && (hits.Length == 0 || hits[0].distance >= delta.magnitude - .005f));
                        string trace = "objetivo=" + PathOf(target) + "; pies=" + feet + "; ojo=" + eye + "; punto=" + point
                            + "; distancia punto=" + delta.magnitude.ToString("F3") + "; rango=" + range + "; primer collider="
                            + (hits.Length == 0 ? "ninguno" : PathOf(hits[0].collider) + "@" + hits[0].point
                                + "; distancia impacto=" + hits[0].distance.ToString("F3"));
                        if (delta.magnitude < best) { best = delta.magnitude; diagnostic = trace; }
                        if (!visible) continue;
                        _c.AimDiagnostic = trace; return true;
                    }
                }
                _c.AimDiagnostic = diagnostic; return false;
            }
        }

        private sealed class Context
        {
            public readonly Scene Scene;
            public readonly int Level;
            private readonly MonoBehaviour[] _components;
            private readonly Transform[] _transforms;
            public readonly Component Driver, Targets, Layout;
            public readonly CampaignFeatureProfile Profile;
            public readonly CharacterController Player;
            public readonly PlayerMovementData Movement;
            public FloorRoute Route;
            public string AimDiagnostic = "rayo: sin consulta", SweepDiagnostic = "barrido: sin consulta";
            private string _occupancyDiagnostic = "ocupación: sin consulta", _supportDiagnostic = "apoyo: sin consulta";
            public string Diagnostic => "N" + Level + "; entrada=" + Entrance + "; "
                + (Route?.Summary ?? "ruta puntos=0; z máxima=sin consulta") + "\n" + AimDiagnostic
                + "\n" + SweepDiagnostic + "\n" + _occupancyDiagnostic + "\n" + _supportDiagnostic;
            public SentinelController Boss => All<SentinelController>().Single(s => s.Id.Value == 1002);
            public AbilityKind RequiredAbility => Level == 2 ? AbilityKind.Magnetism : AbilityKind.Wind;
            public byte InheritedMask => Level == 2 ? (byte)1 : (byte)3;
            public Vector3 Entrance { get; }
            private readonly Bounds _floorBounds;
            private readonly Dictionary<(int, int), Vector3[]> _floorCache = new Dictionary<(int, int), Vector3[]>();
            public Component MissionPrefab => (Component)Reference(Type("Fracture.Networking.FusionAdapter.FusionSessionGateway"), "_missionStatePrefab");
            public Context(Scene scene, int level)
            {
                Scene = scene; Level = level;
                _components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m => m).ToArray();
                _transforms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                Player = Named("Jugador").GetComponent<CharacterController>();
                Movement = (PlayerMovementData)Reference(Player.GetComponent<FpsMotor>(), "_movementData");
                Driver = Type("Fracture.Offline.OfflineSimulationDriver");
                Targets = Type("Fracture.Offline.OfflineTargetComposition");
                Layout = Type("Fracture.Networking.FusionAdapter.NetWorldLayout");
                Profile = One<CampaignFeatureSceneConfig>().Profile;
                Entrance = ((Transform)References(Layout, "_spawnPoints")[0]).position;
                _floorBounds = One<GrenadeSceneConfig>().PlayableBounds;
            }
            public T[] All<T>() where T : MonoBehaviour => _components.OfType<T>().ToArray();
            public T One<T>() where T : MonoBehaviour => All<T>().Single();
            public Component Type(string name) => _components.Single(m => m.GetType().FullName == name);
            public Transform Named(string name) => _transforms.Single(t => t.name == name);
            public bool Solid(Collider col) => col && col.enabled && !col.isTrigger && col.gameObject.activeInHierarchy && col.gameObject.scene == Scene;
            public void Common(Component component)
            {
                Check(component.gameObject.activeInHierarchy, Is.True, component.name);
                Check(component.transform.IsChildOf(Named("Composicion_Offline")) || component.transform.IsChildOf(Named("Composicion_Red")), Is.False, "Fuera de las composiciones: " + component.GetType().Name + " en " + PathOfT(component.transform));
            }
            static string PathOfT(Transform t) => t.parent ? PathOfT(t.parent) + "/" + t.name : t.name;
            public BossUnlockRules Progression(bool granted) => new BossUnlockRules(One<BossUnlockSceneConfig>().Capture(), 58, 1,
                granted ? (byte)(InheritedMask | (Level == 2 ? 2 : 4)) : InheritedMask);
            public void OpenBossGate()
            {
                One<BossUnlockSceneConfig>().Bind(Progression(true));
                var gate = One<BossPermissionGate>(); RebindGate(gate);
                PhysicsApi.SyncTransforms();
                Check(((GameObject)Reference(gate, "_barrier")).activeSelf, Is.False, "Comprobar ((GameObject)Reference(gate, \"_barrier\")).activeSelf");
            }
            public void ActivateOffline()
            {
                Named("Composicion_Red").gameObject.SetActive(false);
                Named("Composicion_Offline").gameObject.SetActive(true);
                PhysicsApi.SyncTransforms();
            }
            private bool RouteSolid(Collider col) => Solid(col) && !col.GetComponentInParent<CharacterController>()
                && !col.GetComponentInParent<SentinelController>(); // actores móviles no son arquitectura ni apoyos
            private Vector3 CapsuleBottom(Vector3 feet) => feet + Player.center
                - Vector3.up * (Player.height / 2 - Player.radius) + Vector3.up * Mathf.Min(.03f, Player.skinWidth);
            private Vector3 CapsuleTop(Vector3 feet) => feet + Player.center
                + Vector3.up * (Player.height / 2 - Player.radius) + Vector3.up * Mathf.Min(.03f, Player.skinWidth);
            // Radio completo: ninguna pared se estrecha. La holgura vertical de 3 cm (< skin=.05) evita
            // falsos solapes tangenciales con los suelos y rampas de unos 20 grados de estas escenas.
            private float QueryRadius => Player.radius;
            public IEnumerable<Collider> Occupants(Vector3 feet, bool includeActors = false)
            {
                var occupants = PhysicsApi.OverlapCapsule(CapsuleBottom(feet), CapsuleTop(feet),
                    QueryRadius, ~0, QueryTriggerInteraction.Ignore).Where(col => includeActors
                        ? Solid(col) && !col.GetComponentInParent<CharacterController>() : RouteSolid(col)).ToArray();
                _occupancyDiagnostic = "ocupación punto=" + feet + "; radio=" + QueryRadius + "; colliders="
                    + string.Join(",", occupants.Select(PathOf));
                return occupants;
            }
            public bool SweepBlocked(Vector3 from, Vector3 to)
            {
                Vector3 delta = to - from;
                if (delta.sqrMagnitude <= .000001f) return false;
                var hits = PhysicsApi.CapsuleCastAll(CapsuleBottom(from), CapsuleTop(from), QueryRadius,
                    delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => RouteSolid(h.collider)).OrderBy(h => h.distance).ToArray();
                SweepDiagnostic = "barrido punto=" + from + " -> " + to + "; distancia=" + delta.magnitude.ToString("F3")
                    + "; primer collider=" + (hits.Length == 0 ? "ninguno" : PathOf(hits[0].collider)
                        + "@" + hits[0].point + "; distancia impacto=" + hits[0].distance.ToString("F3"));
                return hits.Length > 0;
            }
            public Vector3[] FloorPoints(float x, float z)
            {
                var key = (Mathf.RoundToInt(x * 1000), Mathf.RoundToInt(z * 1000));
                if (_floorCache.TryGetValue(key, out var points)) return points;
                return _floorCache[key] = PhysicsApi.RaycastAll(new Vector3(x, _floorBounds.max.y + .1f, z), Vector3.down,
                    _floorBounds.size.y + .2f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(h => RouteSolid(h.collider) && !h.rigidbody && h.normal.y >= Mathf.Cos(Movement.SlopeLimit * Mathf.Deg2Rad)
                        && h.point.y >= Entrance.y - .05f).Select(h => h.point).OrderBy(p => p.y).ToArray();
            }
            public void ClearFloorCache() => _floorCache.Clear();
            public bool Grounded(Vector3 feet)
            {
                int supported = 0;
                foreach (Vector3 offset in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                {
                    Vector3 p = feet + offset * Player.radius * .8f;
                    float tolerance = offset == Vector3.zero ? .06f : .06f
                        + Mathf.Tan(Movement.SlopeLimit * Mathf.Deg2Rad) * Player.radius * .8f;
                    var hits = PhysicsApi.RaycastAll(p + Vector3.up * tolerance, Vector3.down,
                        tolerance * 2, ~0, QueryTriggerInteraction.Ignore).Where(h => RouteSolid(h.collider) && !h.rigidbody)
                        .OrderBy(h => h.distance).ToArray();
                    bool valid = hits.Length > 0 && hits[0].normal.y >= Mathf.Cos(Movement.SlopeLimit * Mathf.Deg2Rad)
                        && Mathf.Abs(hits[0].point.y - feet.y) <= tolerance;
                    _supportDiagnostic = "apoyo punto=" + p + "; pies=" + feet + "; tolerancia=" + tolerance
                        + "; primer collider=" + (hits.Length == 0 ? "ninguno" : PathOf(hits[0].collider) + "@" + hits[0].point
                            + "; distancia=" + hits[0].distance + "; normal=" + hits[0].normal);
                    if (offset == Vector3.zero && !valid) return false;
                    if (valid) ++supported;
                }
                // Centro y al menos dos puntos de huella. Acepta juntas/bordes; no acepta un centro sobre un foso.
                return supported >= 3;
            }
            public ManipulationRegistry RegisterBodies()
            {
                var registry = new ManipulationRegistry();
                try { foreach (var b in References(Targets, "_initialBodies").Cast<ManipulableBody>()) registry.Register(b); return registry; }
                catch { registry.Dispose(); throw; }
            }
        }

        private static float Horizontal(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        private static string PathOf(Component c) => c.transform.parent ? PathOf(c.transform.parent) + "/" + c.name : c.name;
        private static object CatalogEntry(Component layout, string method, int index)
        { object[] args = { index, null }; Check((bool)layout.GetType().GetMethod(method).Invoke(layout, args), Is.True, "Comprobar (bool)layout.GetType().GetMethod(method).Invoke(layout, args)"); return args[1]; }
        private static object Entry(object entry, string name) => entry.GetType().GetField(name).GetValue(entry);
        // EditMode no llama a OnEnable/OnDisable sin ExecuteAlways: se reenlaza solo el observador por reflexión.
        private static void RebindGate(BossPermissionGate gate)
        {
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            typeof(BossPermissionGate).GetMethod("OnDisable", flags).Invoke(gate, null);
            typeof(BossPermissionGate).GetMethod("OnEnable", flags).Invoke(gate, null);
        }

        private static Object Reference(Object owner, string field)
        { using var s = new SerializedObject(owner); var p = s.FindProperty(field); Check(p, Is.Not.Null, owner.name + "." + field); return p.objectReferenceValue; }
        private static int Integer(Object owner, string field)
        { using var s = new SerializedObject(owner); var p = s.FindProperty(field); Check(p, Is.Not.Null, owner.name + "." + field); return p.intValue; }
        private static Component[] References(Object owner, string field)
        {
            using var s = new SerializedObject(owner); var p = s.FindProperty(field); Check(p, Is.Not.Null, owner.name + "." + field);
            return Enumerable.Range(0, p.arraySize).Select(i => (Component)p.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }
        private static T Load<T>(string path) where T : Object
        { T asset = AssetDatabase.LoadAssetAtPath<T>(path); Check(asset, Is.Not.Null, path); return asset; }

        private static void WithScene(int level, Action<Context> test)
        {
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                Scene existing = SceneManager.GetSceneAt(i);
                if (existing.isDirty && !string.IsNullOrEmpty(existing.path))
                    Assert.Inconclusive("Ejecutar con escenas guardadas sin cambios, o con la escena sin título del Test Runner.");
            }
            SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
            SimulationMode mode = PhysicsApi.simulationMode;
            string path = Folder + (level == 2 ? "N2_CampoMagnetico_D058" : "N3_AccesoNucleo_D058") + ".unity";
            bool opened = false;
            try
            {
                PhysicsApi.simulationMode = SimulationMode.Script;
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); opened = true;
                // Ningún SO en TestCaseSource, campos estáticos o antes de OpenScene.
                _current = new Context(scene, level);
                test(_current);
            }
            finally
            {
                try { if (opened) EditorSceneManager.OpenScene(path, OpenSceneMode.Single); }
                finally
                {
                    try
                    {
                        if (previous.Length > 0 && previous.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(previous);
                        else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    }
                    finally { _current = null; PhysicsApi.simulationMode = mode; PhysicsApi.SyncTransforms(); }
                }
            }
        }
    }
}
