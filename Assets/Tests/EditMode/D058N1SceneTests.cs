using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PhysicsApi = UnityEngine.Physics;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    // Montaje guardado B1/B3/B4/B6. No inicia Play, Runner, navegación ni simulación PhysX.
    [TestFixture, Category("Escena"), Category("D058N1Scene")]
    public sealed class D058N1SceneTests
    {
        private const string SceneFolder = "Assets/00_Scenes/Campana/D058/";
        private const string RecoveryPath = "Assets/_SO/D058/B6/PartRecoveryData_D058_B6.asset";
        private const float Delta = .02f;
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void Prologo_ConfiguracionComunYCatalogosOfflineFusionConservanJefeYPesos()
        {
            WithScene(1, c =>
            {
                Assert.That(c.Profile.Uses(CampaignSystems.BossPermissions | CampaignSystems.Equipment
                    | CampaignSystems.ManualSaves | CampaignSystems.Grenades), Is.True);
                var shot = c.One<BaseShotSceneConfig>();
                var boss = c.One<BossUnlockSceneConfig>();
                var traps = c.One<EnvironmentalTrapSceneConfig>();
                Assert.That(traps.Capture(LevelId.N1).Length, Is.EqualTo(2));
                foreach (var config in new Component[] { shot, boss, traps, c.Equipment, c.Grenade, c.One<CampaignSaveSceneConfig>() })
                {
                    Assert.That(config.gameObject.activeInHierarchy, Is.True);
                    Assert.That(config.transform.IsChildOf(c.Named("Composicion_Offline")), Is.False);
                    Assert.That(config.transform.IsChildOf(c.Named("Composicion_Red")), Is.False);
                }
                Assert.That(Reference(shot, "_data"), Is.SameAs(Load<BaseShotData>("Assets/_SO/D058/BaseShotData_D058.asset")));
                Assert.That(shot.World, Is.SameAs(c.One<BaseShotWorld>()));
                Assert.That(shot.World.IsConfigured, Is.True);
                Assert.That(Reference(boss, "_data"), Is.SameAs(Load<BossUnlockData>("Assets/_SO/D058/BossUnlockData_D058.asset")));
                Assert.That(boss.Level, Is.EqualTo(LevelId.N1));
                var row = boss.Capture().Single(r => r.Level == LevelId.N1);
                Assert.That(row.Actor, Is.EqualTo(c.Boss.Id));
                Assert.That(row.Actor.Value, Is.EqualTo(1002UL));
                Assert.That(row.Bit, Is.EqualTo(1));
                Assert.That(row.Grants, Is.EqualTo(AbilityPermissionMask.Push | AbilityPermissionMask.Gravity));
                // D-060 (ampliación): el jefe usa su perfil con rayo, copia del regular salvo _beamEnabled (C1-A2/A3).
                var regular = Load<SentinelData>("Assets/_SO/D058/B7/SentinelData_N1_D058.asset");
                Assert.That(c.Boss.Data, Is.SameAs(Load<SentinelData>("Assets/_SO/D058/D060/SentinelData_JefeN1_D058.asset")));
                Assert.That(c.Boss.Data.BeamSettings.Enabled, Is.True);
                Assert.That(regular.BeamSettings.Enabled, Is.False);
                Assert.That(UnityEditor.EditorJsonUtility.ToJson(c.Boss.Data).Replace("\"_beamEnabled\":true", "\"_beamEnabled\":false").Replace(c.Boss.Data.name, regular.name),
                    Is.EqualTo(UnityEditor.EditorJsonUtility.ToJson(regular)), "Perfil del jefe = regular salvo el rayo.");
                Assert.That(c.Boss.Data.StunSeconds, Is.EqualTo(1.5f));
                Assert.That(c.Boss.Data.StunImmunitySeconds, Is.EqualTo(2f));
                Assert.That(c.Driver.GetComponents<MonoBehaviour>().Any(m => m.GetType().FullName
                    == "Fracture.Offline.OfflineProgressionAdapter" && m.enabled), Is.True);

                Component[] offline = References(c.Driver, "_sentinels");
                Component[] sentinels = References(c.Layout, "_sentinelTemplates");
                Assert.That(sentinels, Is.EqualTo(offline));
                Assert.That(offline, Is.EquivalentTo(c.All<SentinelController>()));
                Assert.That(offline, Does.Contain(c.Boss));
                Assert.That(offline.Cast<SentinelController>().Select(s => s.Id.Value).Distinct().Count(), Is.EqualTo(offline.Length));
                Component[] bodies = References(c.Layout, "_bodyTemplates");
                Component[] initial = References(c.Targets, "_initialBodies");
                Assert.That(bodies, Is.EquivalentTo(initial.Where(b => !b.GetComponent<SentinelController>())));
                Assert.That(bodies.Distinct().Count(), Is.EqualTo(bodies.Length));
                Assert.That((bool)c.Layout.GetType().GetProperty("IsComplete").GetValue(c.Layout), Is.True);
                object entry = CatalogEntry(c.Layout, "TryGetSentinel", Array.IndexOf(sentinels, c.Boss));
                Assert.That(Entry(entry, "Id"), Is.EqualTo(c.Boss.Id));
                Assert.That(Entry(entry, "Data"), Is.SameAs(c.Boss.Data));
                Assert.That(Entry(entry, "Pose"), Is.EqualTo(new Pose(c.Boss.transform.position, c.Boss.transform.rotation)));
                foreach (var trap in traps.Capture(LevelId.N1))
                {
                    int index = Array.IndexOf(bodies, trap.WeightTemplate);
                    Assert.That(index, Is.GreaterThanOrEqualTo(0));
                    Assert.That((int)c.Layout.GetType().GetMethod("BodyCatalogId").Invoke(c.Layout, new object[] { trap.WeightTemplate }),
                        Is.EqualTo(index + 1), "NetProgressionAdapter enlaza el peso vivo por este CatalogId.");
                    object weight = CatalogEntry(c.Layout, "TryGetBody", index);
                    Assert.That(Entry(weight, "Mass"), Is.EqualTo(trap.WeightTemplate.GetComponent<Rigidbody>().mass));
                    Assert.That(Entry(weight, "Data"), Is.SameAs(trap.WeightTemplate.Data));
                    Assert.That(Entry(weight, "Pose"), Is.EqualTo(new Pose(trap.WeightTemplate.transform.position, trap.WeightTemplate.transform.rotation)));
                    Assert.That(Entry(weight, "Scale"), Is.EqualTo(trap.WeightTemplate.transform.lossyScale));
                }
            });
        }

        [Test]
        public void Prologo_DisparoInicialRealAturdeSinNeutralizarNiConcederPermisos()
        {
            WithScene(1, c =>
            {
                c.ActivateOffline();
                var config = c.One<BaseShotSceneConfig>();
                BaseShotSettings s = config.Settings;
                Assert.That(new[] { s.Range, s.Interval, s.Impulse, s.MaxMass, s.MaxSpeed },
                    Is.EqualTo(new[] { 12f, .4f, 3f, 15f, 1.5f }));
                // OpenScene en EditMode no garantiza Awake: inicializar el controlador real, sin navegar.
                typeof(SentinelController).GetMethod("Awake", PrivateInstance).Invoke(c.Boss, null);
                c.Boss.ConfigureCampaignStun(58, 1);
                var rules = new BossUnlockRules(c.One<BossUnlockSceneConfig>().Capture(), 58, 1);
                using var scope = new Scope(c.Profile, rules);
                var player = new PlayerId(1);
                var service = new BaseShotService(scope.Ports, player, config.World, s);
                var rb = c.Boss.GetComponent<Rigidbody>();
                Vector3 pose = rb.position;
                Vector3 target = c.Boss.GetComponentsInChildren<Collider>().First(col => !col.isTrigger).bounds.center;
                int mask = Integer(c.One<BaseShotWorld>(), "_mask");
                Assert.That(mask & (1 << c.Named("Jugador").gameObject.layer), Is.Zero);
                // Línea de tiro libre a 3 m: la geometría de Z1 (Z1_Paso_B) tapa el eje -Z, así que se elige una dirección horizontal despejada.
                Vector3 shot = Vector3.forward, origin = target + Vector3.back * 3f; RaycastHit hit = default; bool clear = false;
                for (int k = 0; k < 16 && !clear; ++k)
                {
                    shot = Quaternion.Euler(0, k * 22.5f, 0) * Vector3.forward; origin = target - shot * 3f;
                    clear = PhysicsApi.Raycast(origin, shot, out hit, s.Range, mask, QueryTriggerInteraction.Ignore)
                        && hit.collider.GetComponentInParent<SentinelController>() == c.Boss;
                }
                Assert.That(clear, Is.True, "Sin línea de tiro libre a 3 m del jefe.");
                Assert.That(hit.collider.GetComponentInParent<SentinelController>(), Is.SameAs(c.Boss));
                int neutralizations = 0;
                c.Boss.Neutralized += _ => ++neutralizations;
                BaseShotResult Fire(ulong sequence, ulong tick, double time) => service.Fire(
                    scope.Ports.Context(new CommandId(player, sequence, 1)), 1, true, origin, shot,
                    new SimulationStep(tick, Delta, time));
                var result = Fire(1, 1, 0);
                Assert.That(result.Accepted && result.Stunned, Is.True);
                Assert.That(c.Boss.IsStunned, Is.True);
                Assert.That(Fire(2, 2, Delta).Reason, Is.EqualTo(BaseShotReason.Cooldown));
                Assert.That(rb.isKinematic, Is.True);
                Assert.That(rb.position, Is.EqualTo(pose));
                Assert.That(c.Boss.State, Is.Not.EqualTo(SentinelState.Neutralized));
                Assert.That(neutralizations, Is.Zero);
                Assert.That(rules.Progression.DefeatedMask, Is.Zero);
                Assert.That(rules.Permissions.Granted, Is.EqualTo(AbilityPermissionMask.None));
            });
        }

        [TestCase(0, "Trampa_A", "Caja_06", 58001UL)]
        [TestCase(1, "Trampa_B", "Caja_07", 58002UL)]
        public void Prologo_TrampasLiberanPeso_YLaCaidaConfiguradaSuperaElUmbralDelJefe(int index, string name, string weightName, ulong id)
        {
            WithScene(1, c =>
            {
                c.ActivateOffline();
                var trap = c.One<EnvironmentalTrapSceneConfig>().Capture(LevelId.N1)[index];
                Assert.That(trap.name, Is.EqualTo(name));
                Assert.That(trap.IsConfigured, Is.True);
                Assert.That(trap.ActionTargetId.Value, Is.EqualTo(id));
                var weight = trap.WeightTemplate;
                Assert.That(weight, Is.SameAs(c.Body(weightName)));
                Assert.That(weight.Data && weight.Data.IsValid, Is.True);
                Assert.That(weight.GetComponent<Collider>().enabled && !weight.GetComponent<Collider>().isTrigger, Is.True);
                Assert.That(weight.transform.lossyScale, Is.EqualTo(Vector3.one));
                var rb = weight.GetComponent<Rigidbody>();
                Assert.That(rb.mass, Is.EqualTo(10f));
                Assert.That(rb.linearDamping, Is.Zero);
                Assert.That(rb.collisionDetectionMode, Is.EqualTo(CollisionDetectionMode.ContinuousDynamic));
                var armed = (Transform)Reference(trap, "_armedPose");
                var clearance = (BoxCollider)Reference(trap, "_clearance");
                Assert.That(Vector3.Distance(weight.transform.position, armed.position), Is.LessThan(.001f));
                Assert.That(clearance.enabled && clearance.isTrigger && clearance.gameObject.activeInHierarchy, Is.True);
                Assert.That(clearance.size, Is.EqualTo(Vector3.one * 1.1f));
                Assert.That(Vector3.Distance(clearance.transform.TransformPoint(clearance.center), armed.position), Is.LessThan(.001f));
                Assert.That(Integer(trap, "_occupants") & (1 << c.Named("Jugador").gameObject.layer), Is.Not.Zero);
                Assert.That(trap.GetComponentsInChildren<Collider>().Any(col => col.enabled && !col.isTrigger), Is.True);
                using var registry = c.RegisterBodies();
                Assert.That(weight.Id.IsValid, Is.True);
                trap.BindAuthority(58, 1, weight, () => true);
                try
                {
                    Assert.That(trap.Armed && rb.isKinematic && rb.useGravity, Is.True);
                    var context = new CampaignActionContext(58, 1, new CommandId(new PlayerId(1), 1, 1), trap.ActionTargetId, trap.ActionTargetGeneration);
                    var interaction = new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(1, Delta, 0), true, context: context);
                    Assert.That(trap.TryInteract(interaction).Reason, Is.EqualTo(InteractionReason.Activated));
                    Assert.That(trap.Armed || rb.isKinematic, Is.False);
                    Assert.That(rb.useGravity, Is.True);
                    Assert.That(c.Boss.State, Is.Not.EqualTo(SentinelState.Neutralized), "Liberar no fabrica neutralización.");

                    // Comprobar la columna sobre un punto de la patrulla guardada, sin mover al jefe ni simular contactos.
                    Vector3[] patrol = c.Boss.CapturePatrolPoints().Select(p => p.position).ToArray();
                    Vector3 crossing = Enumerable.Range(0, patrol.Length)
                        .Select(i => ClosestHorizontal(patrol[i], patrol[(i + 1) % patrol.Length], armed.position))
                        .OrderBy(p => HorizontalDistance(p, armed.position)).First();
                    Assert.That(HorizontalDistance(crossing, armed.position), Is.LessThan(.25f));
                    Bounds weightBounds = weight.GetComponent<Collider>().bounds;
                    float head = c.Boss.GetComponentsInChildren<Collider>().Where(col => !col.isTrigger).Max(col => col.bounds.max.y)
                        - c.Boss.transform.position.y + crossing.y;
                    float fall = weightBounds.min.y - head;
                    Assert.That(fall, Is.GreaterThan(0));
                    Assert.That(PhysicsApi.gravity.y, Is.LessThan(0));
                    float speed = Mathf.Sqrt(2f * -PhysicsApi.gravity.y * fall);
                    Assert.That(SentinelImpactRules.IsNeutralizingImpact(rb.mass, speed, c.Boss.Data), Is.True,
                        "Caída libre nominal: " + fall + " m, " + speed + " m/s. No es una medición de contacto.");
                    Vector3 column = new Vector3(weightBounds.center.x, (head + weightBounds.min.y) * .5f, weightBounds.center.z);
                    Vector3 half = new Vector3(weightBounds.extents.x * .99f, fall * .5f * .99f, weightBounds.extents.z * .99f);
                    Assert.That(PhysicsApi.OverlapBox(column, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                        .Where(col => c.Solid(col) && col.attachedRigidbody != rb && !col.GetComponentInParent<SentinelController>())
                        .Select(PathOf), Is.Empty, "Columna de caída libre de otros sólidos.");

                    // Evidencia sintética con la identidad del peso registrado; no se atribuye al motor de colisiones.
                    var rules = new BossUnlockRules(c.One<BossUnlockSceneConfig>().Capture(), 58, 1);
                    var evidence = new SentinelNeutralized(c.Boss.Id, NeutralizationCause.Impact, 2, weight.Id);
                    Assert.That(rules.AcceptNeutralization(LevelId.N1, evidence, 58, 1), Is.True);
                    Assert.That(rules.Permissions.Granted, Is.EqualTo(AbilityPermissionMask.Push | AbilityPermissionMask.Gravity));
                    Assert.That(rules.AcceptNeutralization(LevelId.N1, evidence, 58, 1), Is.False);
                }
                finally { trap.ReleaseAuthority(); }
            });
        }

        [Test]
        public void Salida_ExigeVencerAlJefe_ParaNoLlegarANivel2SinEmpujeNiGravedad()
        {
            WithScene(1, c =>
            {
                // Prueba manual fc35a23: N1 se podía cerrar sin el jefe y N2 quedaba imposible sin Gravedad.
                var gate = c.One<BossPermissionGate>();
                var source = c.One<BossUnlockSceneConfig>();
                var barrier = (GameObject)Reference(gate, "_barrier");
                Assert.That(Reference(gate, "_source"), Is.SameAs(source));
                Assert.That(Integer(gate, "_permission"), Is.EqualTo((int)AbilityKind.Gravity));
                Assert.That(barrier && barrier != gate.gameObject && !gate.transform.IsChildOf(barrier.transform), Is.True);
                var solid = barrier.GetComponentsInChildren<Collider>(true).Single(col => !col.isTrigger);
                Assert.That(solid.enabled && barrier.activeInHierarchy, Is.True);
                var obstacle = barrier.GetComponent<UnityEngine.AI.NavMeshObstacle>();
                Assert.That(obstacle && obstacle.enabled && obstacle.carving, Is.True);
                // Tapa todo el vano de la compuerta de salida, entre ella y la zona de salida.
                var exit = (Collider)Reference(c.Named("Salida").GetComponent<ExitGate>(), "_barrier");
                var zone = c.Named("Zona_Salida");
                Assert.That(solid.bounds.min.x <= exit.bounds.min.x && solid.bounds.max.x >= exit.bounds.max.x, Is.True);
                Assert.That(solid.bounds.min.z >= exit.bounds.max.z && solid.bounds.max.z < zone.position.z - .5f, Is.True);
                Assert.That(solid.bounds.min.y <= .05f && solid.bounds.max.y >= exit.bounds.max.y - .05f, Is.True);
                var rules = new BossUnlockRules(source.Capture(), 58, 1);
                source.Bind(rules);
                try
                {
                    typeof(BossPermissionGate).GetMethod("OnDisable", PrivateInstance).Invoke(gate, null);
                    typeof(BossPermissionGate).GetMethod("OnEnable", PrivateInstance).Invoke(gate, null);
                    Assert.That(barrier.activeSelf, Is.True, "Sin el jefe la salida queda cerrada.");
                    Assert.That(rules.AcceptNeutralization(LevelId.N1, new SentinelNeutralized(c.Boss.Id, NeutralizationCause.Fall, 1), 58, 1), Is.True);
                    Assert.That(barrier.activeSelf, Is.False, "Vencer al jefe (Empuje y Gravedad) abre la salida.");
                    rules.Restore(2, 0);
                    Assert.That(barrier.activeSelf, Is.True, "Restaurar a antes del jefe vuelve a cerrar.");
                }
                finally { source.Bind(null); barrier.SetActive(true); }
            });
        }

        [Test]
        public void Prologo_BarreraSalaBComparteIdentidadDelJefe_YCompuertaDeRecuperacion()
        {
            WithScene(1, c =>
            {
                var binding = c.Type("Fracture.Networking.FusionAdapter.SentinelGate");
                Assert.That(binding.name, Is.EqualTo("Barrera_SalaB"));
                Assert.That((bool)binding.GetType().GetProperty("IsConfigured").GetValue(binding), Is.True);
                Assert.That((ulong)binding.GetType().GetProperty("SentinelEntityId").GetValue(binding), Is.EqualTo(c.Boss.Id.Value));
                Assert.That(Reference(binding, "_offlineSentinel"), Is.SameAs(c.Boss));
                var gate = (ExitGate)Reference(binding, "_gate");
                var barrier = (Collider)Reference(gate, "_barrier");
                Assert.That(barrier.enabled && barrier.gameObject.activeInHierarchy && !barrier.isTrigger, Is.True);
                Assert.That(Reference(gate, "_navigationBlocker"), Is.Not.Null);
                var bank = Bank(c, 1002, 0);
                Assert.That(bank.RequiredGate, Is.EqualTo(581001UL));
                Assert.That(c.Grenade.GateOpen(bank.RequiredGate), Is.False);
                gate.SetOpen(true);
                Assert.That(c.Grenade.GateOpen(bank.RequiredGate), Is.True);
                gate.SetOpen(false);
                Assert.That(c.Grenade.GateOpen(bank.RequiredGate), Is.False);
                Assert.That(SentinelGateRules.ShouldOpen(c.Boss.Id.Value, true, c.Boss.Id.Value, SentinelState.Neutralized), Is.True);
                Assert.That(SentinelGateRules.ShouldOpen(c.Boss.Id.Value, false, c.Boss.Id.Value, SentinelState.Neutralized), Is.False);
            });
        }

        [TestCase(1001), TestCase(1002), TestCase(1003)]
        public void Partes_BancoCeroCoincideConEscena_YPresentacionInicialNoDesplazaElReto(int id)
        {
            WithScene(1, c =>
            {
                Assert.That(c.Equipment.CaptureParts(c.Profile), Is.EquivalentTo(c.Parts));
                var part = c.Parts.Single(p => p.ActionTargetId.Value == (ulong)id);
                var bank = Bank(c, id, 0);
                Assert.That(Vector3.Distance(bank.Position, part.transform.position), Is.LessThan(.001f));
                Vector3 before = part.transform.position;
                c.Grenade.PresentParts(WeaponInventoryRules.CreateInitial(c.Equipment.Catalog), c.Parts, true);
                Assert.That(part.transform.position, Is.EqualTo(before));
                Assert.That(part.ActionTargetGeneration, Is.EqualTo(1UL));
                Assert.That(part.GetComponentsInChildren<Collider>().All(col => col.enabled && !col.isTrigger), Is.True);
                Assert.That(c.Grenade.Recovery.ClearanceRadius, Is.EqualTo(.4f));
            });
        }

        [TestCase(1001, 1002, AbilityKind.Push, false), TestCase(1001, 1003, AbilityKind.Push, false), TestCase(1002, 1003, AbilityKind.Push, false)]
        [TestCase(1001, 1002, AbilityKind.Gravity, false), TestCase(1001, 1003, AbilityKind.Gravity, false), TestCase(1002, 1003, AbilityKind.Gravity, false)]
        [TestCase(1001, 1002, AbilityKind.Push, true), TestCase(1001, 1003, AbilityKind.Push, true), TestCase(1002, 1003, AbilityKind.Push, true)]
        [TestCase(1001, 1002, AbilityKind.Gravity, true), TestCase(1001, 1003, AbilityKind.Gravity, true), TestCase(1002, 1003, AbilityKind.Gravity, true)]
        public void Recuperacion_ExplosionOPerdidaCambiaUbicacionYGeneracion_EnElMismoSegmento(int first, int second, AbilityKind ability, bool lost)
        {
            WithScene(1, c =>
            {
                var permissions = new BossUnlockRules(c.One<BossUnlockSceneConfig>().Capture(), 58, 1, 1);
                using var scope = new Scope(c.Profile, permissions);
                using var equipment = new EquipmentRules(scope.Ports, c.Equipment.Catalog, c.Equipment.Profile, LevelId.N1);
                var player = new PlayerId(1);
                equipment.ObservePlayer(player, 2, 7, true);
                var physics = new FlightPhysics { Lost = lost };
                Vector3 launcher = new Vector3(0, 0, 26);
                int segment = c.Grenade.SegmentAt(launcher);
                Assert.That(segment, Is.EqualTo(1));
                var runtime = new GrenadeRuntime(scope.Ports, equipment, c.Equipment.Catalog, LevelId.N1,
                    c.Grenade.Settings, c.Grenade.Recovery.Capture(), physics, _ => segment, c.Grenade.GateOpen);
                ulong sequence = 0, tick = 0;
                double time = 0;
                ulong[] ids = null; // D-067: se montan las 3 partes; preparar reserva dos (first/second ya no eligen).
                foreach (ulong id in new ulong[] { 1001, 1002, 1003 }) Assert.That(Collect(id, 1), Is.EqualTo(WeaponPickupResult.Accepted));
                for (int cycle = 1; cycle <= 3; ++cycle)
                {
                    Assert.That(Act(true, false), Is.True);
                    Assert.That(equipment.Snapshot.GrenadeAbility, Is.EqualTo(ability));
                    ids = equipment.Snapshot.Parts.Where(p => p.State == WeaponPartState.ReservedForGrenade).Select(p => p.Id).ToArray();
                    Assert.That(ids.Length, Is.EqualTo(2));
                    WeaponPartSnapshot[] before = equipment.Snapshot.Parts.Where(p => ids.Contains(p.Id)).ToArray();
                    // Ocultar las reservas como hacen los adaptadores; la física de vuelo es el único doble.
                    c.Grenade.PresentParts(equipment.Snapshot, c.Parts, true, ushort.MaxValue);
                    Assert.That(Act(false, true), Is.True);
                    ulong flight = runtime.Flight.Generation;
                    time = lost ? time + Delta : runtime.Flight.ExpiresAt;
                    runtime.Step(new SimulationStep(++tick, Delta, time));
                    Assert.That(runtime.GrenadeInFlight || equipment.Snapshot.GrenadePrepared, Is.False);
                    Assert.That(runtime.Recover(flight), Is.False);
                    Assert.That(physics.Explosions, Is.EqualTo(lost ? 0 : cycle));
                    // Paridad de réplica admitida. La holgura real de TODOS los bancos se audita aparte,
                    // incluidos los defectuosos con Ignore; la máscara no certifica su admisión física.
                    c.Grenade.PresentParts(equipment.Snapshot, c.Parts, true, ushort.MaxValue);
                    foreach (var old in before)
                    {
                        var part = equipment.Snapshot.Parts.Single(p => p.Id == old.Id);
                        Assert.That(part.State, Is.EqualTo(WeaponPartState.Available));
                        Assert.That(part.Generation, Is.EqualTo(old.Generation + 1));
                        Assert.That(part.LocationId, Is.Not.EqualTo(old.LocationId));
                        var bank = Bank(c, (int)part.Id, (int)part.LocationId);
                        Assert.That(bank.Segment, Is.EqualTo(segment));
                        Assert.That(bank.RequiredGate == 0 || c.Grenade.GateOpen(bank.RequiredGate), Is.True);
                        Assert.That(runtime.CapturePartRecoveries().Single(r => r.PartId == part.Id).Cycle, Is.EqualTo((ulong)cycle));
                        var pickup = c.Parts.Single(p => p.ActionTargetId.Value == part.Id);
                        Assert.That(Vector3.Distance(pickup.transform.position, bank.Position), Is.LessThan(.001f));
                        Assert.That(pickup.ActionTargetGeneration, Is.EqualTo(part.Generation));
                        Assert.That(Collect(part.Id, old.Generation), Is.EqualTo(WeaponPickupResult.Obsolete));
                        Assert.That(Collect(part.Id, part.Generation), Is.EqualTo(WeaponPickupResult.Accepted));
                    }
                }
                WeaponPickupResult Collect(ulong id, ulong generation) => equipment.Collect(scope.Ports.Context(
                    new CommandId(player, ++sequence, 7), new EntityId(id), generation));
                bool Act(bool prepare, bool launch)
                {
                    time += Delta;
                    return runtime.Act(scope.Ports.Context(new CommandId(player, ++sequence, 2)), equipment.Snapshot.EquipmentRevision,
                        prepare, launch, ability, MagneticPolarity.Positive, launcher, Vector3.forward, new SimulationStep(++tick, Delta, time));
                }
            });
        }

        [Test]
        public void Reto1003_ParteApoyadaEnRepisa_YBalanceDeGravedadAdecuadoALaCaja()
        {
            WithScene(1, c =>
            {
                c.ActivateOffline();
                // Complementa D058Retos: no repite trayectorias, rayos exteriores ni controles negativos.
                var root = c.Named("Reto_1003_D058");
                var shelf = root.GetComponentsInChildren<Collider>().Single(col => col.name == "Repisa");
                var box = c.Body("Caja_Reto_1003");
                var pickup = c.Parts.Single(p => p.ActionTargetId.Value == 1003);
                Assert.That(shelf.enabled && !shelf.isTrigger && !shelf.attachedRigidbody, Is.True);
                Assert.That(pickup.transform.position.y, Is.EqualTo(shelf.bounds.max.y).Within(.001f));
                Assert.That(shelf.bounds.Contains(pickup.transform.position + Vector3.down * .001f), Is.True);
                Assert.That(box.GetComponent<Rigidbody>().mass, Is.EqualTo(25f));
                var gravity = (AbilityData)Reference(c.Targets, "_gravityAbility");
                Assert.That(gravity.Kind, Is.EqualTo(AbilityKind.Gravity));
                Assert.That(box.Capabilities & ManipulationCapabilities.Gravity, Is.Not.Zero);
                Assert.That(gravity.MaxMass, Is.GreaterThanOrEqualTo(box.GetComponent<Rigidbody>().mass));
                Assert.That(gravity.ReferenceMass, Is.EqualTo(25f));
                Assert.That(gravity.GravityFactor, Is.LessThan(0));
                Assert.That(gravity.MaxRiseSpeed, Is.EqualTo(.5f));
                Assert.That(gravity.Duration, Is.EqualTo(5f));
                Assert.That(pickup.transform.position.x, Is.GreaterThan(box.GetComponent<Collider>().bounds.max.x));
            });
        }

        [TestCase(0, 58410UL), TestCase(1, 58411UL)]
        public void Guardado_EstacionesN1YSeisPosesCoincidenConLosPerfilesFirmados(int index, ulong id)
        {
            WithScene(1, c =>
            {
                var save = c.One<CampaignSaveSceneConfig>();
                Assert.That(save.Level, Is.EqualTo(LevelId.N1));
                Assert.DoesNotThrow(() => save.Validate(c.Profile));
                Assert.That(save.Stations, Is.EquivalentTo(c.All<SaveStation>()));
                var station = save.Stations[index];
                Assert.That(station.Data, Is.SameAs(Load<SaveStationData>("Assets/_SO/D058/B4/SaveStationData_N1_S" + index + "_D058.asset")));
                Assert.That(station.Data.StationId, Is.EqualTo(id));
                Assert.That(station.Data.HoldSeconds, Is.EqualTo(1f));
                Assert.That(station.Data.Range, Is.EqualTo(2.5f));
                Assert.That(station.isActiveAndEnabled, Is.True);
                Assert.That(station.GetComponentsInChildren<Collider>().Any(col => col.enabled && !col.isTrigger), Is.True);
                Pose[] poses = save.CapturePlayerPoses(id);
                Vector3[] expected = station.Data.RestoreProfile.PlayerPositions;
                float[] yaw = station.Data.RestoreProfile.PlayerYaw;
                Assert.That(poses.Length, Is.EqualTo(3));
                Assert.That(station.Data.Capture().Level, Is.EqualTo(LevelId.N1));
                Assert.That(save.Transient, Is.SameAs(c.Grenade));
                c.ActivateOffline();
                var player = c.Named("Jugador").GetComponent<CharacterController>();
                for (int i = 0; i < poses.Length; ++i)
                {
                    Assert.That(Vector3.Distance(poses[i].position, expected[i]), Is.LessThan(.001f));
                    Assert.That(Quaternion.Angle(poses[i].rotation, Quaternion.Euler(0, yaw[i], 0)), Is.LessThan(.01f));
                    Assert.That(c.Grenade.PlayableBounds.Contains(poses[i].position), Is.True);
                    Vector3 feet = poses[i].position + Vector3.up * .02f;
                    Assert.That(PhysicsApi.OverlapCapsule(feet + Vector3.up * player.radius,
                        feet + Vector3.up * (player.height - player.radius), player.radius, ~0, QueryTriggerInteraction.Ignore)
                        .Where(col => c.Solid(col) && !col.transform.IsChildOf(player.transform)).Select(PathOf), Is.Empty,
                        "Pose de restauración " + i + " libre para la cápsula real.");
                }
            });
        }

        [TestCase(1), TestCase(2), TestCase(3)]
        public void Auditoria_CadaBancoEstaEnLimitesYSegmentoDeclarados_YConservaOrdenPersistente(int level)
        {
            WithScene(level, c =>
            {
                Assert.That(c.Grenade.Recovery, Is.SameAs(Load<PartRecoveryData>(RecoveryPath)));
                Assert.That(c.Grenade.Recovery.Capture().Length, Is.EqualTo(72));
                Assert.That(c.Grenade.Recovery.ClearanceRadius, Is.EqualTo(.4f));
                Assert.DoesNotThrow(() => c.Grenade.Validate(c.Profile));
                var content = c.One<CampaignSaveSceneConfig>().Data.CreateContent(c.Profile);
                foreach (ulong part in c.Equipment.Catalog.Find((WeaponKind)level).Parts)
                {
                    var banks = c.Grenade.Recovery.Banks.Where(b => b.Part == part).ToArray();
                    Assert.That(banks.Length, Is.EqualTo(level == 1 ? 4 : 10));
                    Assert.That(banks.Select(b => b.Location), Is.EqualTo(Enumerable.Range(0, banks.Length).Select(i => (ulong)i)));
                    Assert.DoesNotThrow(() => c.Grenade.Recovery.RequireLocations(part, content.Parts.Single(p => p.Id == part).Locations));
                    foreach (var bank in banks)
                    {
                        Assert.That(c.Grenade.PlayableBounds.Contains(bank.Position), Is.True, part + "/" + bank.Location);
                        Assert.That(c.Grenade.SegmentAt(bank.Position), Is.EqualTo(bank.Segment), part + "/" + bank.Location);
                    }
                }
            });
        }

        // Fuentes puras: no cargan SO antes de OpenScene. Nueve regresiones conocidas se mantienen abajo con Ignore.
        private static readonly HashSet<(int Part, int Location)> KnownGeometryDefects = new HashSet<(int, int)>
        { (1003, 2), (2003, 4), (3001, 1), (3001, 8), (3002, 3), (3003, 2), (3003, 8), (2002, 8), (3002, 5) };
        private static IEnumerable<TestCaseData> ClearBanks()
        {
            for (int level = 1; level <= 3; ++level)
                for (int suffix = 1; suffix <= 3; ++suffix)
                    for (int location = 0; location < (level == 1 ? 4 : 10); ++location)
                    {
                        int part = level * 1000 + suffix;
                        if (!KnownGeometryDefects.Contains((part, location))) yield return new TestCaseData(part, location);
                    }
        }

        [TestCaseSource(nameof(ClearBanks))]
        public void Auditoria_BancoConHolguraRealDeCeroComaCuatro_YFueraDeTodoSolido(int part, int location) => AssertBankGeometry(part, location);

        [TestCase(1003, 2), TestCase(2003, 4)]
        public void Auditoria_RegresionBancosInvadidosPorGeometriaEstatica(int part, int location) => AssertBankGeometry(part, location);

        [TestCase(3001, 1), TestCase(3001, 8), TestCase(3002, 3), TestCase(3003, 2), TestCase(3003, 8)]
        public void Auditoria_RegresionPivotesDentroDeCarriles(int part, int location) => AssertBankGeometry(part, location);

        [TestCase(2002, 8), TestCase(3002, 5)]
        public void Auditoria_RegresionBancosOcupadosPorCajasIniciales(int part, int location) => AssertBankGeometry(part, location);

        private static void AssertBankGeometry(int part, int location)
        {
            WithScene(part / 1000, c =>
            {
                c.ActivateOffline();
                var bank = Bank(c, part, location);
                var pickup = c.Parts.Single(p => p.ActionTargetId.Value == (ulong)part);
                float radius = c.Grenade.Recovery.ClearanceRadius;
                Assert.That(radius, Is.EqualTo(.4f));
                Vector3 center = bank.Position + Vector3.up * (radius + .05f);
                // ~0 deliberado: auditar incluso sólidos que una máscara de producción hubiera omitido.
                // Única exclusión: visual/collider propio de la parte, como en PresentParts.
                Collider[] sphere = PhysicsApi.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore)
                    .Where(col => c.Solid(col) && !col.transform.IsChildOf(pickup.transform)).ToArray();
                Collider[] pivot = PhysicsApi.OverlapSphere(bank.Position, .001f, ~0, QueryTriggerInteraction.Ignore)
                    .Where(col => c.Solid(col) && !col.transform.IsChildOf(pickup.transform) && StrictlyInside(col, bank.Position)).ToArray();
                // Las ubicaciones alternativas (Location > 0) quedan a 1 m o más, en horizontal, de toda geometría de los retos §6.
                var retos = location == 0 ? new Collider[0] : SceneManager.GetActiveScene().GetRootGameObjects()
                    .SelectMany(go => go.GetComponentsInChildren<Transform>(true))
                    .Where(t => t.name.StartsWith("Reto_", StringComparison.Ordinal) && t.name.EndsWith("_D058", StringComparison.Ordinal))
                    .SelectMany(t => t.GetComponentsInChildren<Collider>(true)).Where(col => !col.isTrigger).ToArray();
                var margin = retos.Where(col =>
                {
                    Vector3 probe = new Vector3(bank.Position.x, col.bounds.center.y, bank.Position.z), q = col.bounds.ClosestPoint(probe);
                    return new Vector2(probe.x - q.x, probe.z - q.z).magnitude < 1f;
                }).ToArray();
                string[] failures = sphere.Select(col => "Holgura " + (col.attachedRigidbody ? "cuerpo inicial: " : "estática: ") + PathOf(col))
                    .Concat(pivot.Select(col => "Pivote interior: " + PathOf(col)))
                    .Concat(margin.Select(col => "A menos de 1 m del reto: " + PathOf(col))).ToArray();
                Assert.That(failures, Is.Empty, part + "/" + location + ": holgura de 0,4 m y pivote fuera de sólidos; el apoyo superficial no cuenta.");
            });
        }

        private static bool StrictlyInside(Collider collider, Vector3 point)
        {
            // Seis sondas evitan confundir el apoyo exacto sobre suelo/repisa con un punto interior.
            foreach (Vector3 axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
                foreach (float sign in new[] { -1f, 1f })
                {
                    Vector3 probe = point + axis * (sign * .0001f);
                    if ((collider.ClosestPoint(probe) - probe).sqrMagnitude > 1e-12f) return false;
                }
            return true;
        }

        private static Vector3 ClosestHorizontal(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 d = b - a; d.y = 0;
            Vector3 offset = p - a; offset.y = 0;
            float t = d.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(offset, d) / d.sqrMagnitude) : 0;
            return Vector3.Lerp(a, b, t);
        }
        private static float HorizontalDistance(Vector3 a, Vector3 b) { a.y = b.y = 0; return Vector3.Distance(a, b); }
        private static string PathOf(Component component) => component.transform.parent
            ? PathOf(component.transform.parent) + "/" + component.name : component.name;
        private static PartRecoveryData.Bank Bank(Context c, int part, int location) => c.Grenade.Recovery.Banks.Single(b => b.Part == (ulong)part && b.Location == (ulong)location);
        private static object CatalogEntry(Component layout, string method, int index)
        {
            object[] args = { index, null };
            Assert.That((bool)layout.GetType().GetMethod(method).Invoke(layout, args), Is.True);
            return args[1];
        }
        private static object Entry(object entry, string field) => entry.GetType().GetField(field).GetValue(entry);
        private static int Integer(Object owner, string field)
        {
            using var serialized = new SerializedObject(owner);
            return serialized.FindProperty(field).intValue;
        }
        private static Object Reference(Object owner, string field)
        {
            using var serialized = new SerializedObject(owner);
            var property = serialized.FindProperty(field);
            Assert.That(property, Is.Not.Null, owner.name + "." + field);
            return property.objectReferenceValue;
        }
        private static Component[] References(Object owner, string field)
        {
            using var serialized = new SerializedObject(owner);
            var property = serialized.FindProperty(field);
            Assert.That(property, Is.Not.Null, owner.name + "." + field);
            return Enumerable.Range(0, property.arraySize).Select(i => (Component)property.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }
        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);
            return asset;
        }

        private static void WithScene(int level, Action<Context> test)
        {
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                Scene existing = SceneManager.GetSceneAt(i);
                if (existing.isDirty && !string.IsNullOrEmpty(existing.path))
                    Assert.Inconclusive("Ejecutar con escenas guardadas sin cambios, o con la escena sin título del Test Runner.");
            }
            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            SimulationMode previousMode = PhysicsApi.simulationMode;
            string path = SceneFolder + (level == 1 ? "N1_Experimento_D058" : level == 2 ? "N2_CampoMagnetico_D058" : "N3_AccesoNucleo_D058") + ".unity";
            bool opened = false;
            try
            {
                PhysicsApi.simulationMode = SimulationMode.Script;
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                opened = true;
                // Cargar los SO DESPUÉS de OpenScene. No conservar referencias Unity entre casos.
                test(new Context(scene));
            }
            finally
            {
                try { if (opened) EditorSceneManager.OpenScene(path, OpenSceneMode.Single); }
                finally
                {
                    try
                    {
                        if (previousSetup.Length > 0 && previousSetup.All(s => !string.IsNullOrEmpty(s.path)))
                            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
                        else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    }
                    finally { PhysicsApi.simulationMode = previousMode; PhysicsApi.SyncTransforms(); }
                }
            }
        }

        private sealed class Context
        {
            public readonly Scene Scene;
            private readonly Transform[] _transforms;
            private readonly MonoBehaviour[] _components;
            public readonly Component Driver, Targets, Layout;
            public readonly GrenadeSceneConfig Grenade;
            public readonly EquipmentSceneConfig Equipment;
            public readonly CampaignFeatureProfile Profile;
            public SentinelController Boss => Named("Centinela_Z1").GetComponent<SentinelController>();
            public WeaponPartPickup[] Parts => All<WeaponPartPickup>();
            public Context(Scene scene)
            {
                Scene = scene;
                _transforms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                _components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m => m).ToArray();
                Driver = Type("Fracture.Offline.OfflineSimulationDriver");
                Targets = Type("Fracture.Offline.OfflineTargetComposition");
                Layout = Type("Fracture.Networking.FusionAdapter.NetWorldLayout");
                Grenade = One<GrenadeSceneConfig>();
                Equipment = One<EquipmentSceneConfig>();
                Profile = One<CampaignFeatureSceneConfig>().Profile;
            }
            public Transform Named(string name) => _transforms.Single(t => t.name == name);
            public T[] All<T>() where T : MonoBehaviour => _components.OfType<T>().ToArray();
            public T One<T>() where T : MonoBehaviour => All<T>().Single();
            public Component Type(string fullName) => _components.Single(m => m.GetType().FullName == fullName);
            public ManipulableBody Body(string name) => Named(name).GetComponent<ManipulableBody>();
            public bool Solid(Collider col) => col && col.enabled && !col.isTrigger && col.gameObject.activeInHierarchy && col.gameObject.scene == Scene;
            public void ActivateOffline()
            {
                Named("Composicion_Red").gameObject.SetActive(false);
                Named("Composicion_Offline").gameObject.SetActive(true);
                PhysicsApi.SyncTransforms();
            }
            public ManipulationRegistry RegisterBodies()
            {
                var registry = new ManipulationRegistry();
                try
                {
                    foreach (var body in References(Targets, "_initialBodies").Cast<ManipulableBody>()) registry.Register(body);
                    return registry;
                }
                catch { registry.Dispose(); throw; }
            }
        }
        private sealed class Scope : IDisposable
        {
            public readonly CampaignRuntimePorts Ports;
            public Scope(CampaignFeatureProfile profile, IAbilityPermissionSource permissions)
            { Ports = new CampaignRuntimePorts(profile, 58); Ports.BindPermissions(permissions); }
            public void Dispose() => Ports.Close();
        }
        private sealed class FlightPhysics : IGrenadePhysics
        {
            public bool Lost;
            public int Explosions;
            public bool TryExit(Vector3 origin, Vector3 forward, out Vector3 position) { position = origin + forward; return true; }
            public GrenadeFlight Advance(GrenadeFlight flight, in SimulationStep step, out bool lost) { lost = Lost; return flight; }
            public string Explode(GrenadeFlight flight, in SimulationStep step) { ++Explosions; return "Explosión de prueba"; }
        }
    }
}
