using System;
using System.Collections.Generic;
using System.Linq;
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
    // Montaje guardado B6/B7. Offline/Fusion se inspeccionan sin añadir referencias al asmdef.
    [TestFixture, Category("Escena"), Category("D058RivalesGranada")]
    public sealed class D058RivalesGranadaSceneTests
    {
        private const string SceneFolder = "Assets/00_Scenes/Campana/D058/";
        private const string B6Folder = "Assets/_SO/D058/B6/";
        private const float Delta = .02f;

        [TestCase(2), TestCase(3)]
        public void Rivales_MontajeDificultadIdentidadesYCatalogosCoincidenConOffline(int level)
        {
            WithScene(level, c =>
            {
                SentinelController[] offline = References(c.Driver, "_sentinels").Cast<SentinelController>().ToArray();
                Component[] templates = References(c.Layout, "_sentinelTemplates");
                Assert.That(offline.Length, Is.EqualTo(level == 2 ? 8 : 7)); // D-063: + 3 microrrobots de emboscada
                Assert.That(templates, Is.EqualTo(offline));
                Assert.That(c.All<SentinelController>(), Is.EquivalentTo(offline), "No dejar actores fuera del conductor.");
                Assert.That(offline.All(s => s && s.Id.IsValid), Is.True);
                Assert.That(offline.Select(s => s.Id.Value).Distinct().Count(), Is.EqualTo(offline.Length));
                Assert.That(offline.Last(s => !s.name.StartsWith("Centinela_Emboscada")), Is.SameAs(c.Rival)); // D-062: la emboscada va tras el rival.
                Assert.That(c.Rival.Id.Value, Is.EqualTo(level == 2 ? 1004UL : 1003UL));

                SentinelData data = Load<SentinelData>("Assets/_SO/D058/B7/SentinelData_N" + level + "_D058.asset");
                Assert.That(data.IsValid, Is.True);
                Assert.That(data.Kind, Is.EqualTo(SentinelKind.Sentinel));
                Assert.That(data.PatrolSpeed, Is.EqualTo(level == 2 ? 2.6f : 2.8f));
                Assert.That(data.ChaseSpeed, Is.EqualTo(level == 2 ? 5.2f : 5.5f)); // C1-A3
                Assert.That(data.ProximityRadius, Is.EqualTo(3.5f));
                Assert.That(data.FieldOfViewDegrees, Is.EqualTo(130f));
                Assert.That(data.LoseSightTime, Is.EqualTo(3.5f));
                Assert.That(data.SearchDuration, Is.EqualTo(5f));
                Assert.That(data.DetectionRange, Is.EqualTo(level == 2 ? 12f : 13f));
                Assert.That(data.DetectionDelay, Is.EqualTo(level == 2 ? .3f : .25f));
                Assert.That(data.BeamSettings.Enabled, Is.False, "D-060: los Centinelas normales no disparan.");
                foreach (var actor in offline.Where(s => s.Data.Kind == SentinelKind.Sentinel && s.Id.Value != 1002UL && !s.name.StartsWith("Centinela_Emboscada"))) // D-062: perfil propio
                    Assert.That(actor.Data, Is.SameAs(data), actor.name + ": perfil regular del nivel.");
                if (level == 3)
                {
                    // D-060 (ampliación): el jefe 1002 de N3 usa su perfil con rayo, copia del regular salvo _beamEnabled.
                    var bossData = offline.Single(s => s.Id.Value == 1002UL).Data;
                    Assert.That(bossData, Is.SameAs(Load<SentinelData>("Assets/_SO/D058/D060/SentinelData_JefeN3_D058.asset")));
                    Assert.That(bossData.BeamSettings.Enabled, Is.True);
                    Assert.That(UnityEditor.EditorJsonUtility.ToJson(bossData).Replace("\"_beamEnabled\":true", "\"_beamEnabled\":false").Replace(bossData.name, data.name),
                        Is.EqualTo(UnityEditor.EditorJsonUtility.ToJson(data)), "Perfil del jefe = regular salvo el rayo.");
                }
                if (level == 2)
                    Assert.That(offline.Single(s => s.Data.Kind == SentinelKind.Guardian).Data,
                        Is.SameAs(Load<SentinelData>("Assets/_SO/D058/SentinelData_Guardian_D058.asset")));

                Assert.That(c.Rival.enabled && c.Rival.gameObject.activeSelf, Is.True);
                Assert.That(c.Rival.GetComponent<NavMeshAgent>(), Is.Not.Null);
                Assert.That(c.Rival.GetComponent<Rigidbody>().isKinematic, Is.True);
                Assert.That(References(c.Targets, "_initialBodies"), Does.Contain(c.Rival.GetComponent<ManipulableBody>()));
                Assert.That(c.Rival.GetComponent<MagnetismBody>(), Is.Null);
                Assert.That(c.Rival.GetComponent<WindBody>(), Is.Null);
                Transform[] patrol = c.Rival.CapturePatrolPoints();
                Vector3[] expected = level == 2
                    ? new[] { new Vector3(-5, 0, 35), new Vector3(8, 0, 35) }
                    : new[] { new Vector3(-2, 0, 35), new Vector3(8, 0, 29) };
                Assert.That(patrol.Length, Is.EqualTo(2));
                for (int i = 0; i < patrol.Length; ++i)
                {
                    Assert.That(patrol[i] && patrol[i].gameObject.scene == c.Scene, Is.True);
                    Assert.That(Vector3.Distance(patrol[i].position, expected[i]), Is.LessThan(.001f));
                    Assert.That(c.Grenade.SegmentAt(patrol[i].position), Is.EqualTo(2), "Patrulla en zona 2.");
                }
                Assert.That(References(c.Rival, "_targets"), Does.Contain(c.Named("Jugador")));
                BoxCollider[] zones = c.Rival.CaptureNeutralizationZones();
                Assert.That(zones, Is.Not.Empty);
                foreach (var zone in zones)
                {
                    Assert.That(zone && zone.gameObject.scene == c.Scene && zone.enabled
                        && zone.isTrigger && zone.gameObject.activeInHierarchy, Is.True);
                    Assert.That(zone.size.x > 0 && zone.size.y > 0 && zone.size.z > 0, Is.True);
                }
                var ids = offline.Select(s => s.Id.Value).ToArray();
                using (var saved = new SerializedObject(c.One<CampaignSaveSceneConfig>()))
                {
                    SerializedProperty enemies = saved.FindProperty("_enemyIds");
                    Assert.That(Enumerable.Range(0, enemies.arraySize)
                        .Select(i => enemies.GetArrayElementAtIndex(i).ulongValue), Is.EqualTo(ids));
                }
                foreach (var profile in c.One<CampaignSaveSceneConfig>().Data.CreateContent(c.Profile).Profiles
                    .Where(p => p.Level == (LevelId)level))
                    Assert.That(profile.EnemyIds, Is.EquivalentTo(ids), "SafeRestore también debe incluir al rival.");

                Assert.That((bool)c.Layout.GetType().GetProperty("IsComplete").GetValue(c.Layout), Is.True);
                object entry = SentinelEntry(c, Array.IndexOf(templates, c.Rival));
                Assert.That(Entry(entry, "Id"), Is.EqualTo(c.Rival.Id));
                Assert.That(Entry(entry, "Data"), Is.SameAs(data));
                Assert.That(Entry(entry, "Pose"), Is.EqualTo(new Pose(c.Rival.transform.position, c.Rival.transform.rotation)));
                Assert.That(Entry(entry, "Mass"), Is.EqualTo(c.Rival.Data.BodyMassOverride > 0f ? c.Rival.Data.BodyMassOverride : c.Rival.GetComponent<Rigidbody>().mass)); // D-063: masa de perfil 75
                Assert.That(Entry(entry, "Scale"), Is.EqualTo(c.Rival.transform.lossyScale));
            });
        }

        [TestCase(2), TestCase(3)]
        public void Rivales_VisualEnElMismoIndice_SeCopiaConMallasSinFisicaNiLogica(int level)
        {
            WithScene(level, c =>
            {
                Component[] templates = References(c.Layout, "_sentinelTemplates");
                Component[] visuals = References(c.Layout, "_sentinelVisualTemplates");
                Assert.That(visuals.Length, Is.EqualTo(templates.Length));
                int index = Array.IndexOf(templates, c.Rival);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                var visual = visuals[index] as Transform;
                Assert.That(visual, Is.Not.Null);
                Assert.That(visual.parent, Is.SameAs(c.Rival.transform));
                Assert.That(Entry(SentinelEntry(c, index), "Visual"), Is.SameAs(visual));
                Assert.That(visual.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(visual.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                Assert.That(visual.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.gameObject.activeSelf), Is.True);
                foreach (var original in c.Rival.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                    .Where(r => !r.transform.IsChildOf(visual)))
                    Assert.That(original.enabled, Is.False, "La malla sustituida no debe superponerse al rival.");

                Type presentation = c.Layout.GetType().Assembly.GetType("Fracture.Networking.FusionAdapter.SentinelVisualPresentation", true);
                Assert.That((bool)presentation.GetMethod("CanCopy").Invoke(null, new object[] { visual }), Is.True);
                var parent = new GameObject("D058_Test_VisualRival");
                try
                {
                    var copy = (GameObject)presentation.GetMethod("Create").Invoke(null, new object[] { visual, parent.transform });
                    Renderer[] sourceRenderers = visual.GetComponentsInChildren<Renderer>(true);
                    Renderer[] copiedRenderers = copy.GetComponentsInChildren<Renderer>(true);
                    Assert.That(copiedRenderers.Length, Is.EqualTo(sourceRenderers.Length));
                    for (int i = 0; i < sourceRenderers.Length; ++i)
                    {
                        Assert.That(Mesh(copiedRenderers[i]), Is.SameAs(Mesh(sourceRenderers[i])));
                        Assert.That(copiedRenderers[i].sharedMaterials, Is.EqualTo(sourceRenderers[i].sharedMaterials));
                        Assert.That(copiedRenderers[i].enabled, Is.EqualTo(sourceRenderers[i].enabled));
                    }
                    Assert.That(copy.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(copy.GetComponentsInChildren<Rigidbody>(true), Is.Empty);
                    Assert.That(copy.GetComponentsInChildren<MonoBehaviour>(true), Is.Empty);
                }
                finally { Object.DestroyImmediate(parent); }
            });
        }

        [TestCase(2), TestCase(3)]
        public void Rivales_PatrullaConectadaATravesDeNavMesh_YCaidaAmbientalSinSueloBloqueante(int level)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                var agent = c.Rival.GetComponent<NavMeshAgent>();
                var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
                Transform[] patrol = c.Rival.CapturePatrolPoints();
                var starts = patrol.Select(p => Sample(p.position, c.Rival.Data.NavMeshSnapDistance, filter)).ToArray();
                AssertPath(Sample(c.Rival.transform.position, c.Rival.Data.NavMeshSnapDistance, filter), starts[0], filter);
                for (int i = 0; i < starts.Length; ++i) AssertPath(starts[i], starts[(i + 1) % starts.Length], filter);
                Assert.That(c.Rival.CaptureNeutralizationZones().Any(zone => ReachableFall(c, zone, starts, filter, agent.radius)),
                    Is.True, c.Rival.name + ": necesita un borde alcanzable, entrada despejada y caída dentro de una zona registrada.");
            });
        }

        [TestCase(2), TestCase(3)]
        public void Granada_DatosB6RecetaNivelYComposicionesConectados(int level)
        {
            WithScene(level, c =>
            {
                Assert.That(Reference(c.Grenade, "_data"), Is.SameAs(Load<GrenadeData>(B6Folder + "GrenadeData_D058_B6.asset")));
                Assert.That(c.Grenade.Recovery, Is.SameAs(Load<PartRecoveryData>(B6Folder + "PartRecoveryData_D058_B6.asset")));
                Assert.That(c.Grenade.Level, Is.EqualTo((LevelId)level));
                Assert.That(c.Equipment.Level, Is.EqualTo(c.Grenade.Level));
                Assert.DoesNotThrow(() => c.Grenade.Validate(c.Profile));
                GrenadeSettings settings = c.Grenade.Settings;
                Assert.That(new[] { settings.Speed, settings.Lift, settings.Fuse, settings.Radius }, Is.EqualTo(new[] { 8f, 2f, 1f, 4f }));
                Assert.That(settings.PushMass, Is.EqualTo(80f));
                Assert.That(settings.GravityMass, Is.EqualTo(100f));
                Assert.That(settings.BodyLimit, Is.EqualTo(4));
                Assert.That(c.One<CampaignSaveSceneConfig>().Transient, Is.SameAs(c.Grenade));
                var recipe = c.Equipment.Catalog.Find((WeaponKind)level);
                Assert.That(recipe.Supports(level == 2 ? AbilityKind.Magnetism : AbilityKind.Wind), Is.True);
                Assert.That(recipe.Supports(AbilityKind.Gravity), Is.False);
                Assert.That(recipe.Supports(AbilityKind.Push), Is.False);
                Component offline = c.Type("Fracture.Offline.OfflineGrenadeAdapter");
                Assert.That(offline.transform.IsChildOf(c.Named("Jugador")), Is.True);
                Assert.That(Reference(offline, "_hud"), Is.Not.Null);
                // El adaptador de red vive en el prefab de misión; no puede referenciar el HUD de escena.
                Component gateway = c.Type("Fracture.Networking.FusionAdapter.FusionSessionGateway");
                var missionPrefab = Reference(gateway, "_missionStatePrefab") as Component;
                Assert.That(missionPrefab, Is.Not.Null);
                Assert.That(missionPrefab.GetComponents<MonoBehaviour>().Any(m => m
                    && m.GetType().FullName == "Fracture.Networking.FusionAdapter.NetGrenadeWorld"), Is.True);
            });
        }

        [TestCase(2), TestCase(3)]
        public void Granada_ExplosionRealFiltraCapacidadesMasaYActores_DeTodosLosCuerposDelNivel(int level)
        {
            WithScene(level, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                using var wind = level == 3 ? new WindSimulation(c.One<WindSceneConfig>()) : null;
                if (wind != null) foreach (var body in c.One<WindSceneConfig>().OfflineBodies)
                    wind.Register(checked((int)body.Manipulable.Id.Value), body);
                ManipulableBody[] bodies = References(c.Targets, "_initialBodies").Cast<ManipulableBody>().ToArray();
                var challenge = c.Named("Caja_Reto_" + (level == 2 ? 2002 : 3002)).GetComponent<ManipulableBody>();
                Assert.That(bodies, Does.Contain(challenge));
                Assert.That(challenge.Capabilities, Is.EqualTo(ManipulationCapabilities.Push));
                Assert.That(challenge.Data, Is.SameAs(Load<ManipulableData>("Assets/_SO/D058/ManipulableData_Caja_SoloEmpuje_D058.asset")));
                Assert.That(challenge.GetComponent<Rigidbody>().mass, Is.EqualTo(level == 2 ? 100f : 80f));
                foreach (var body in bodies)
                {
                    bool actor = body.GetComponentInParent<IStunnable>() != null || body.GetComponentInParent<IPlayerMotor>() != null;
                    // Los actores (Centinelas/rivales) no llevan ManipulableData: usan sus capacidades serializadas.
                    Assert.That(body.Id.IsValid && (actor || (body.Data && body.Data.IsValid)), Is.True, body.name);
                    var rb = body.GetComponent<Rigidbody>();
                    Assert.That(rb.mass, Is.GreaterThan(0));
                    var magnetic = body.GetComponent<MagnetismBody>();
                    var windBody = body.GetComponent<WindBody>();
                    foreach (AbilityKind ability in new[] { AbilityKind.Push, AbilityKind.Gravity, AbilityKind.Magnetism, AbilityKind.Wind })
                    {
                        bool expected = !actor && (ability == AbilityKind.Push
                            ? (body.Capabilities & ManipulationCapabilities.Push) != 0 && rb.mass <= c.Grenade.Settings.PushMass
                            : ability == AbilityKind.Gravity
                                ? (body.Capabilities & ManipulationCapabilities.Gravity) != 0 && rb.mass <= c.Grenade.Settings.GravityMass
                                : ability == AbilityKind.Magnetism ? magnetic && magnetic.IsAvailable
                                : windBody && windBody.IsAvailable && wind != null && wind.AcceptsGrenade(windBody));
                        int accepted = 0;
                        Action<ManipulationCapabilities> observe = _ => ++accepted;
                        body.ManipulationAccepted += observe;
                        Vector3 velocity = rb.linearVelocity;
                        try
                        {
                            var projectile = new GrenadeProjectile(c.Grenade.Settings, c.Grenade.CollisionLayers, c.Grenade.PlayableBounds,
                                candidate => candidate == body, (b, sign) => { ++accepted; return true; },
                                (b, p, d, t) => { ++accepted; return true; }, b => wind != null && wind.AcceptsGrenade(b));
                            string result = projectile.Explode(Flight(ability, rb.worldCenterOfMass), new SimulationStep(1, Delta, 0));
                            Assert.That(result, Is.EqualTo("Granada: " + (expected ? 1 : 0) + " cuerpos afectados"), body.name + "/" + ability);
                            Assert.That(accepted, Is.EqualTo(expected ? 1 : 0), body.name + "/" + ability);
                            Assert.That(body.HasGravityEffect, Is.EqualTo(expected && ability == AbilityKind.Gravity));
                            if (actor) Assert.That(body.GetComponent<SentinelController>().State, Is.Not.EqualTo(SentinelState.Neutralized));
                        }
                        finally
                        {
                            body.ManipulationAccepted -= observe;
                            body.RestoreGravity();
                            if (!rb.isKinematic) rb.linearVelocity = velocity;
                        }
                    }
                }
            });
        }

        [TestCase(MagneticPolarity.Positive), TestCase(MagneticPolarity.Negative)]
        public void N2_GranadaCargaMagneticaReal_IncluyeCajaSoloEmpujeSinLimiteDeMasaDeEmpuje(MagneticPolarity sign)
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                MagnetismSceneConfig config = c.One<MagnetismSceneConfig>();
                Assert.That(config.IsConfigured, Is.True);
                Assert.That(config.OfflineBodies.Select(b => b.GetComponent<ManipulableBody>()),
                    Is.EquivalentTo(References(c.Layout, "_bodyTemplates").Cast<ManipulableBody>()
                        .Where(b => b.GetComponent<MagnetismBody>())));
                foreach (var body in config.OfflineBodies)
                {
                    // Cupos independientes sin iniciar una recuperación de poses del nivel.
                    using var simulation = new MagnetismSimulation(config);
                    foreach (var registered in config.OfflineBodies)
                        simulation.Register(checked((int)registered.Id.Value), registered);
                    var target = body.GetComponent<ManipulableBody>();
                    var projectile = new GrenadeProjectile(c.Grenade.Settings, c.Grenade.CollisionLayers, c.Grenade.PlayableBounds,
                        candidate => candidate == target, (b, s) => simulation.ApplyGrenade(b, s), null);
                    Assert.That(projectile.Explode(Flight(AbilityKind.Magnetism, body.Body.worldCenterOfMass, sign),
                        new SimulationStep(1, Delta, 0)), Is.EqualTo("Granada: 1 cuerpos afectados"), body.name);
                    Assert.That(body.Polarity, Is.EqualTo(sign), body.name);
                    Assert.That(target.HasGravityEffect, Is.False);
                }
            });
        }

        [Test]
        public void N3_VientoDeGranadaExigeRegistroYAdmiteMasaMaxima_ExcluyeExcesoYRetorno()
        {
            WithScene(3, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                WindSceneConfig config = c.One<WindSceneConfig>();
                Assert.That(config.IsConfigured, Is.True);
                Assert.That(config.Data.Settings.MaxMass, Is.EqualTo(80f));
                var challenge = c.Named("Caja_Reto_3002").GetComponent<WindBody>();
                Assert.That(config.OfflineBodies, Does.Contain(challenge));
                using var simulation = new WindSimulation(config);
                foreach (var body in config.OfflineBodies)
                {
                    Assert.That(body.IsAvailable, Is.True, body.name);
                    Assert.That(simulation.AcceptsGrenade(body), Is.False, "Cuerpo disponible pero sin registro de viento.");
                    simulation.Register(checked((int)body.Manipulable.Id.Value), body);
                    Assert.That(simulation.AcceptsGrenade(body), Is.EqualTo(body.Body.mass <= config.Data.Settings.MaxMass), body.name);
                }
                float original = challenge.Body.mass;
                try
                {
                    challenge.Body.mass = config.Data.Settings.MaxMass + .01f;
                    Assert.That(simulation.AcceptsGrenade(challenge), Is.False);
                    Assert.That(simulation.ApplyGrenade(challenge, new PlayerId(1), Vector3.right, new SimulationStep(1, Delta, 0)), Is.False);
                    challenge.Body.mass = config.Data.Settings.MaxMass;
                    Assert.That(simulation.AcceptsGrenade(challenge), Is.True, "La frontera de masa es inclusiva.");
                    challenge.BeginReturn();
                    Assert.That(simulation.AcceptsGrenade(challenge), Is.False);
                    challenge.EndReturn();
                    var projectile = new GrenadeProjectile(c.Grenade.Settings, c.Grenade.CollisionLayers, c.Grenade.PlayableBounds,
                        b => b == challenge.Manipulable, null, (b, p, d, t) => simulation.ApplyGrenade(b, p, d, t), simulation.AcceptsGrenade);
                    Assert.That(projectile.Explode(Flight(AbilityKind.Wind, challenge.Body.worldCenterOfMass),
                        new SimulationStep(2, Delta, Delta)), Is.EqualTo("Granada: 1 cuerpos afectados"));
                    Assert.That(simulation.Rules.Currents.Length, Is.EqualTo(1));
                    Vector3 before = challenge.Body.linearVelocity;
                    Assert.That(simulation.Step(2, Delta), Is.True);
                    Assert.That(challenge.Body.linearVelocity.x, Is.GreaterThan(before.x));
                    Assert.That(challenge.Body.linearVelocity.y, Is.EqualTo(before.y));
                    Assert.That(challenge.Manipulable.HasGravityEffect, Is.False);
                    simulation.Unregister(checked((int)challenge.Manipulable.Id.Value));
                    Assert.That(simulation.AcceptsGrenade(challenge), Is.False);
                    Assert.That(simulation.Rules.Currents, Is.Empty);
                }
                finally { challenge.EndReturn(); challenge.Body.mass = original; }
            });
        }

        [TestCase(2), TestCase(3)]
        public void Recuperacion_BancosDelNivelPorSegmentoYOrdenPersistenteSonValidos(int level)
        {
            WithScene(level, c =>
            {
                PartRecoveryData data = c.Grenade.Recovery;
                PartRecoveryBank[] banks = data.Capture();
                Assert.That(banks.Length, Is.EqualTo(72));
                Assert.That(data.ClearanceRadius, Is.EqualTo(.4f));
                var content = c.One<CampaignSaveSceneConfig>().Data.CreateContent(c.Profile);
                foreach (var part in c.Equipment.Catalog.Find((WeaponKind)level).Parts)
                {
                    PartRecoveryData.Bank[] rows = data.Banks.Where(b => b.Part == part).ToArray();
                    Assert.That(rows.Length, Is.EqualTo(10));
                    Assert.That(rows.Select(b => b.Location), Is.EqualTo(Enumerable.Range(0, 10).Select(i => (ulong)i)));
                    Assert.DoesNotThrow(() => data.RequireLocations(part, content.Parts.Single(p => p.Id == part).Locations));
                    foreach (var bank in rows)
                    {
                        Assert.That(c.Grenade.SegmentAt(bank.Position), Is.EqualTo(bank.Segment), part + "/" + bank.Location);
                        Assert.That(c.Grenade.PlayableBounds.Contains(bank.Position), Is.True);
                    }
                    for (int segment = 1; segment <= 3; ++segment)
                    {
                        Assert.That(rows.Count(b => b.Segment == segment && b.RequiredGate == 0), Is.GreaterThanOrEqualTo(3));
                        foreach (var previous in rows)
                        {
                            int chosen = PartRecoveryRules.Select(banks, part, previous.Location, 1, segment, _ => false);
                            Assert.That(chosen, Is.GreaterThanOrEqualTo(0), "Hay alternativa con todas las compuertas cerradas.");
                            Assert.That(banks[chosen].Location, Is.Not.EqualTo(previous.Location));
                            Assert.That(banks[chosen].Segment, Is.EqualTo(segment));
                            Assert.That(banks[chosen].RequiredGate, Is.Zero);
                        }
                    }
                }
            });
        }

        [TestCase(2, 1, false), TestCase(2, 2, false), TestCase(2, 3, false)]
        [TestCase(3, 1, false), TestCase(3, 2, false), TestCase(3, 3, false)]
        [TestCase(2, 1, true), TestCase(2, 2, true), TestCase(2, 3, true)]
        [TestCase(3, 1, true), TestCase(3, 2, true), TestCase(3, 3, true)]
        public void Recuperacion_ExplosionOPerdidaRotaReservasEnElSegmento_YRechazaGeneracionVieja(int level, int segment, bool lost)
        {
            WithScene(level, c =>
            {
                var scope = new CampaignRuntimePorts(c.Profile, 58);
                scope.BindPermissions(new PermissionSource());
                try
                {
                    using var equipment = new EquipmentRules(scope, c.Equipment.Catalog, c.Equipment.Profile, (LevelId)level);
                    var player = new PlayerId(1);
                    equipment.ObservePlayer(player, 2, 7, true);
                    var physics = new FlightPhysics { Lost = lost };
                    Vector3 launcher = c.Grenade.Recovery.Banks.First(b => b.Part / 1000 == (ulong)level && b.Segment == segment).Position;
                    var runtime = new GrenadeRuntime(scope, equipment, c.Equipment.Catalog, (LevelId)level,
                        c.Grenade.Settings, c.Grenade.Recovery.Capture(), physics,
                        _ => c.Grenade.SegmentAt(launcher), c.Grenade.GateOpen);
                    ulong sequence = 0, tick = 0;
                    double time = 0;
                    ulong[] ids = c.Equipment.Catalog.Find((WeaponKind)level).Parts.Take(2).ToArray();
                    AbilityKind ability = level == 2 ? AbilityKind.Magnetism : AbilityKind.Wind;
                    foreach (ulong id in c.Equipment.Catalog.Find((WeaponKind)level).Parts) /* D-067: arma montada */ Assert.That(Collect(id, 1), Is.EqualTo(WeaponPickupResult.Accepted));
                    for (int cycle = 1; cycle <= 3; ++cycle)
                    {
                        WeaponPartSnapshot[] before = equipment.Snapshot.Parts.Where(p => ids.Contains(p.Id)).ToArray();
                        Assert.That(Act(true, false), Is.True);
                        Assert.That(equipment.Snapshot.GrenadeAbility, Is.EqualTo(ability));
                        Assert.That(equipment.Snapshot.Parts.Count(p => p.State == WeaponPartState.ReservedForGrenade), Is.EqualTo(2));
                        Assert.That(Act(false, true), Is.True);
                        ulong flightGeneration = runtime.Flight.Generation;
                        time = lost ? time + Delta : runtime.Flight.ExpiresAt;
                        runtime.Step(new SimulationStep(++tick, Delta, time));
                        Assert.That(runtime.GrenadeInFlight || equipment.Snapshot.GrenadePrepared, Is.False);
                        Assert.That(runtime.Recover(flightGeneration), Is.False, "Recuperar el mismo vuelo dos veces no muta el inventario.");
                        Assert.That(physics.Explosions, Is.EqualTo(lost ? 0 : cycle));
                        foreach (var old in before)
                        {
                            var part = equipment.Snapshot.Parts.Single(p => p.Id == old.Id);
                            Assert.That(part.State, Is.EqualTo(WeaponPartState.Available));
                            Assert.That(part.Generation, Is.EqualTo(old.Generation + 1));
                            Assert.That(part.LocationId, Is.Not.EqualTo(old.LocationId));
                            var bank = c.Grenade.Recovery.Banks.Single(b => b.Part == part.Id && b.Location == part.LocationId);
                            Assert.That(bank.Segment, Is.EqualTo(segment));
                            Assert.That(bank.RequiredGate == 0 || c.Grenade.GateOpen(bank.RequiredGate), Is.True);
                            Assert.That(runtime.CapturePartRecoveries().Single(r => r.PartId == part.Id).Cycle, Is.EqualTo((ulong)cycle));
                            // El proxy aplica la admisión ya decidida por el host; no sustituye la prueba de holgura de PhysX.
                            ushort mask = c.Grenade.PresentParts(equipment.Snapshot, c.Parts, true, ushort.MaxValue);
                            Assert.That(mask, Is.Not.Zero);
                            var pickup = c.Parts.Single(p => p.ActionTargetId.Value == part.Id);
                            Assert.That(Vector3.Distance(pickup.transform.position, bank.Position), Is.LessThan(.001f));
                            Assert.That(pickup.ActionTargetGeneration, Is.EqualTo(part.Generation));
                            Assert.That(Collect(part.Id, old.Generation), Is.EqualTo(WeaponPickupResult.Obsolete));
                            Assert.That(Collect(part.Id, part.Generation), Is.EqualTo(WeaponPickupResult.Accepted));
                        }
                    }

                    WeaponPickupResult Collect(ulong id, ulong generation) => equipment.Collect(scope.Context(
                        new CommandId(player, ++sequence, 7), new Fracture.Contracts.EntityId(id), generation));
                    bool Act(bool prepare, bool launch)
                    {
                        time += Delta;
                        return runtime.Act(scope.Context(new CommandId(player, ++sequence, 2)),
                            equipment.Snapshot.EquipmentRevision, prepare, launch, ability, MagneticPolarity.Positive,
                            launcher, Vector3.forward, new SimulationStep(++tick, Delta, time));
                    }
                }
                finally { scope.Close(); }
            });
        }

        [TestCase(2001), TestCase(3001), TestCase(3003)]
        public void Recuperacion_BancoCeroConservaLaPosicionOriginalDeLaParte(int part) => AssertOriginalBank(part);

        [TestCase(2002), TestCase(2003), TestCase(3002)]
        public void Recuperacion_BancoCeroDePartesDeRetoDebeActualizarseSinSacarlasDeSuSala(int part) => AssertOriginalBank(part);

        private static void AssertOriginalBank(int part)
        {
            WithScene(part / 1000, c =>
            {
                var pickup = c.Parts.Single(p => p.ActionTargetId.Value == (ulong)part);
                var bank = c.Grenade.Recovery.Banks.Single(b => b.Part == (ulong)part && b.Location == 0);
                Assert.That(Vector3.Distance(bank.Position, pickup.transform.position), Is.LessThan(.001f),
                    "Location 0 debe conservar el reto inicial, incluso antes de preparar una granada.");
                Vector3 original = pickup.transform.position;
                c.Grenade.PresentParts(WeaponInventoryRules.CreateInitial(c.Equipment.Catalog), c.Parts, true, ushort.MaxValue);
                Assert.That(pickup.transform.position, Is.EqualTo(original));
            });
        }

        // No se exige un camino hasta el centro subterráneo del trigger: se busca un borde y una columna de caída libres.
        private static bool ReachableFall(Context c, BoxCollider zone, Vector3[] starts, NavMeshQueryFilter filter, float radius)
        {
            Bounds bounds = zone.bounds;
            float inset = radius + .05f, y = starts[0].y;
            if (bounds.max.y >= y || bounds.size.x <= 2 * inset || bounds.size.z <= 2 * inset) return false;
            foreach (Vector3 fall in FallColumns(bounds, y, inset))
            {
                Vector3 landing = new Vector3(fall.x, bounds.center.y, fall.z);
                if (PhysicsApi.CheckSphere(fall + Vector3.up * radius, radius, c.Grenade.CollisionLayers, QueryTriggerInteraction.Ignore)
                    || PhysicsApi.SphereCast(fall + Vector3.up * radius, radius, Vector3.down, out _,
                        y - landing.y + radius, c.Grenade.CollisionLayers, QueryTriggerInteraction.Ignore)) continue;
                if (!NavMesh.SamplePosition(fall, out var rim, radius * 2 + .75f, filter)
                    || Mathf.Abs(rim.position.y - y) > .2f) continue;
                if (!starts.All(start => HasPath(start, rim.position, filter))) continue;
                Vector3 from = rim.position + Vector3.up * (radius + .1f);
                Vector3 to = fall + Vector3.up * (radius + .1f), delta = to - from;
                if (PhysicsApi.SphereCast(from, radius, delta.normalized, out _, delta.magnitude,
                    c.Grenade.CollisionLayers, QueryTriggerInteraction.Ignore)) continue;
                TestContext.WriteLine(c.Rival.name + ": borde " + rim.position + " -> caída " + landing + " en " + zone.name);
                return true;
            }
            return false;
        }

        private static IEnumerable<Vector3> FallColumns(Bounds bounds, float y, float inset)
        {
            for (float x = bounds.min.x + inset; x <= bounds.max.x - inset; x += .25f)
                for (float z = bounds.min.z + inset; z <= bounds.max.z - inset; z += .25f)
                    yield return new Vector3(x, y, z);
        }

        private static Vector3 Sample(Vector3 position, float distance, NavMeshQueryFilter filter)
        {
            Assert.That(NavMesh.SamplePosition(position, out var hit, distance, filter), Is.True, "Patrulla fuera del NavMesh: " + position);
            return hit.position;
        }
        private static bool HasPath(Vector3 start, Vector3 end, NavMeshQueryFilter filter)
        {
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(start, end, filter, path) && path.status == NavMeshPathStatus.PathComplete;
        }
        private static void AssertPath(Vector3 start, Vector3 end, NavMeshQueryFilter filter)
            => Assert.That(HasPath(start, end, filter), Is.True, "Ruta incompleta: " + start + " -> " + end);
        private static UnityEngine.Mesh Mesh(Renderer renderer) => renderer is SkinnedMeshRenderer skin
            ? skin.sharedMesh : renderer.GetComponent<MeshFilter>().sharedMesh;
        private static GrenadeFlight Flight(AbilityKind ability, Vector3 position, MagneticPolarity sign = MagneticPolarity.Positive)
            => new GrenadeFlight(1, new PlayerId(1), ability, sign, position, Vector3.zero, Vector3.right, 1);
        private static object SentinelEntry(Context c, int index)
        {
            object[] args = { index, null };
            Assert.That((bool)c.Layout.GetType().GetMethod("TryGetSentinel").Invoke(c.Layout, args), Is.True);
            return args[1];
        }
        private static object Entry(object entry, string field) => entry.GetType().GetField(field).GetValue(entry);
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
                // No bloquear por la escena sin título del Test Runner; tampoco guardar ni descartar trabajo del usuario.
                if (existing.isDirty && !string.IsNullOrEmpty(existing.path))
                    Assert.Inconclusive("Ejecutar con escenas guardadas sin cambios, o con la escena sin título del Test Runner.");
            }
            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            SimulationMode previousMode = PhysicsApi.simulationMode;
            string path = SceneFolder + (level == 2 ? "N2_CampoMagnetico_D058" : "N3_AccesoNucleo_D058") + ".unity";
            bool opened = false;
            try
            {
                PhysicsApi.simulationMode = SimulationMode.Script;
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                opened = true;
                // OpenScene descarga assets no referenciados: cargar los SO solo a partir de aquí, en cada caso.
                test(new Context(scene, level));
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
            public readonly SentinelController Rival;
            public readonly GrenadeSceneConfig Grenade;
            public readonly EquipmentSceneConfig Equipment;
            public readonly CampaignFeatureProfile Profile;
            public WeaponPartPickup[] Parts => All<WeaponPartPickup>();
            public Context(Scene scene, int level)
            {
                Scene = scene;
                _transforms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                _components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(m => m).ToArray();
                Driver = Type("Fracture.Offline.OfflineSimulationDriver");
                Targets = Type("Fracture.Offline.OfflineTargetComposition");
                Layout = Type("Fracture.Networking.FusionAdapter.NetWorldLayout");
                Rival = Named(level == 2 ? "Rival_M3" : "Rival_M4").GetComponent<SentinelController>();
                Assert.That(Rival, Is.Not.Null);
                Grenade = One<GrenadeSceneConfig>();
                Equipment = One<EquipmentSceneConfig>();
                Profile = One<CampaignFeatureSceneConfig>().Profile;
            }
            public Transform Named(string name) => _transforms.Single(t => t.name == name);
            public T[] All<T>() where T : MonoBehaviour => _components.OfType<T>().ToArray();
            public T One<T>() where T : MonoBehaviour => All<T>().Single();
            public Component Type(string fullName) => _components.Single(m => m.GetType().FullName == fullName);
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
        private sealed class PermissionSource : IAbilityPermissionSource
        {
            public AbilityPermissionSnapshot Permissions => new AbilityPermissionSnapshot((AbilityPermissionMask)15, 1);
            public event Action<AbilityPermissionSnapshot> PermissionsChanged { add { } remove { } }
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
