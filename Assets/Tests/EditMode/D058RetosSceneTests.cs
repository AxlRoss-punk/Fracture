using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using PhysicsApi = UnityEngine.Physics;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    // Pruebas del montaje guardado, sin Play Mode ni dependencias directas de Offline/Fusion.
    [TestFixture, Category("Escena"), Category("D058Retos")]
    public sealed class D058RetosSceneTests
    {
        private const string SceneFolder = "Assets/00_Scenes/Campana/D058/";
        private const string BoxDataPath = "Assets/_SO/Physics/ManipulableData_Caja.asset";
        private const string PushOnlyPath = "Assets/_SO/D058/ManipulableData_Caja_SoloEmpuje_D058.asset";
        private const string SliderPath = "Assets/_SO/D058/Deslizador_Metal_D058.physicMaterial";
        private const string RailPath = "Assets/_SO/Physics/Suelo_N3_Deslizante.physicMaterial";
        private const float Delta = .02f, RequiredWidth = .8f, Reach = 2.5f;
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [TestCase(1), TestCase(2), TestCase(3)]
        public void Montaje_AnadeCuerposAlFinal_YConservaDatosMaterialYElegibilidad(int level)
        {
            WithScene(level, c =>
            {
                string[] names = level == 1 ? new[] { "Caja_Reto_1003" }
                    : level == 2 ? new[] { "Caja_Reto_2002", "Iman_Cuna_2002", "Caja_Reto_2003" }
                    : new[] { "Caja_Reto_3002" };
                float[] masses = level == 1 ? new[] { 25f } : level == 2 ? new[] { 100f, 150f, 15f } : new[] { 80f };
                Component[] initial = References(c.Targets, "_initialBodies");
                Component[] templates = References(c.Layout, "_bodyTemplates");
                AssertSuffix(initial, names);
                AssertSuffix(templates, names);
                Assert.That(initial.Length, Is.EqualTo(level == 1 ? 15 /* D-063: 3 microrrobots */ : level == 2 ? 18 /* D-063 */ : 19 /* D-063 */));
                Assert.That(templates.Length, Is.EqualTo(level == 1 ? 9 : level == 2 ? 10 : 12));
                Assert.That((bool)c.Layout.GetType().GetProperty("IsComplete").GetValue(c.Layout), Is.True);

                if (level == 2) AssertSuffix(c.One<MagnetismSceneConfig>().OfflineBodies, names);
                if (level == 3)
                {
                    AssertSuffix(c.One<WindSceneConfig>().OfflineBodies, names);
                    Assert.That(c.One<MagnetismSceneConfig>().OfflineBodies.Any(b => b.name == names[0]), Is.False);
                    PhysicsMaterial rail = Load<PhysicsMaterial>(RailPath);
                    Assert.That(c.Named("Carril_Reto_3002").GetComponent<Collider>().sharedMaterial, Is.SameAs(rail));
                    AssertMaterial(rail, .12f, .12f);
                }

                for (int i = 0; i < names.Length; ++i)
                {
                    ManipulableBody body = c.Body(names[i]);
                    bool pushOnly = names[i] == "Caja_Reto_2002" || names[i] == "Caja_Reto_3002";
                    bool magnetic = level == 2;
                    Assert.That(body.Data, Is.SameAs(Load<ManipulableData>(pushOnly ? PushOnlyPath : BoxDataPath)));
                    Assert.That(body.Data.IsValid, Is.True);
                    Assert.That(body.Capabilities, Is.EqualTo(pushOnly ? ManipulationCapabilities.Push
                        : ManipulationCapabilities.Push | ManipulationCapabilities.Gravity));
                    Rigidbody rb = body.GetComponent<Rigidbody>();
                    Assert.That(rb.mass, Is.EqualTo(masses[i]));
                    Assert.That(rb.isKinematic, Is.False);
                    Assert.That(rb.useGravity, Is.True);
                    Assert.That(rb.constraints, Is.EqualTo(RigidbodyConstraints.None));
                    Assert.That(body.transform.lossyScale, Is.EqualTo(names[i] == "Iman_Cuna_2002"
                        ? new Vector3(1.2f, 3f, .8f) : Vector3.one * 1.5f));
                    Assert.That(body.GetComponent<MagnetismBody>() != null, Is.EqualTo(magnetic));
                    Assert.That(body.GetComponent<WindBody>() != null, Is.EqualTo(level == 3));
                    PhysicsMaterial material = names[i] == "Caja_Reto_2002" ? Load<PhysicsMaterial>(SliderPath) : null;
                    Assert.That(body.GetComponent<Collider>().sharedMaterial, Is.EqualTo(material));
                    if (material) AssertMaterial(material, .06f, .04f);

                    int index = Array.IndexOf(templates, body);
                    Assert.That(index, Is.GreaterThanOrEqualTo(0));
                    object[] args = { index, null };
                    Assert.That((bool)c.Layout.GetType().GetMethod("TryGetBody").Invoke(c.Layout, args), Is.True);
                    object entry = args[1];
                    Assert.That(Entry(entry, "Mass"), Is.EqualTo(masses[i]));
                    Assert.That(Entry(entry, "Data"), Is.SameAs(body.Data));
                    Assert.That(Entry(entry, "Scale"), Is.EqualTo(body.transform.lossyScale));
                    Assert.That(Entry(entry, "Pose"), Is.EqualTo(new Pose(body.transform.position, body.transform.rotation)));
                    Assert.That(Entry(entry, "Material"), Is.EqualTo(material));
                    Assert.That(Entry(entry, "Magnetic"), Is.EqualTo(magnetic));
                    AssertCopiedTemplate(c, index, body, material);
                }
                foreach (int id in level == 1 ? new[] { 1003 } : level == 2 ? new[] { 2002, 2003 } : new[] { 3002 })
                {
                    Assert.That(c.Named("Reto_" + id + "_D058").parent, Is.Null);
                    Assert.That(c.Named("Parte_" + id).GetComponent<WeaponPartPickup>(), Is.Not.Null);
                }
            });
        }

        [TestCase(1003), TestCase(2002), TestCase(2003), TestCase(3002)]
        public void Geometria_NoRecogeDesdeFuera_EnSueloNiDuranteSalto(int id)
        {
            WithScene(id / 1000, c =>
            {
                c.ActivateOffline();
                Assert.That(Aperture(c, id).Width, Is.LessThan(RequiredWidth), "El paso comienza cerrado.");
                AssertExteriorRays(c, id);
            });
        }

        [Test]
        public void Reto1003_GravedadRealElevaCaja_YDejaPasoDeOchentaCentimetros()
        {
            WithScene(1, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 1003);
                var body = c.Body("Caja_Reto_1003");
                Assert.That(Apply(body, c.Gravity, Vector3.right, true).Accepted, Is.True);
                Assert.That(body.HasGravityEffect, Is.True);
                Assert.That(body.GetComponent<Rigidbody>().useGravity, Is.False);
                for (int tick = 0; tick < 225; ++tick)
                {
                    registry.Simulate(new SimulationStep((ulong)tick, Delta, tick * (double)Delta));
                    PhysicsApi.Simulate(Delta);
                    Assert.That(body.GetComponent<Rigidbody>().linearVelocity.y, Is.LessThanOrEqualTo(.501f));
                }
                AssertSolved(c, 1003, new Vector3(10f, 1.75f, 36.85f));
                Assert.That(body.GetComponent<Collider>().bounds.min.y - c.Child(1003, "Repisa").bounds.max.y,
                    Is.GreaterThanOrEqualTo(c.Player.height));
            });
        }

        [Test]
        public void Reto1003_ControlNegativo_EmpujeContraTopeNoAbre()
        {
            WithScene(1, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 1003);
                Assert.That(Apply(c.Body("Caja_Reto_1003"), c.Push, Vector3.right, false).Accepted, Is.True);
                AssertClosedWhileSimulating(c, 1003, 225);
            });
        }

        [Test]
        public void Reto2002_ParMagneticoDesplazaCajaALaCuna_YAbrePaso()
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 2002);
                var boxBody = c.Body("Caja_Reto_2002");
                var magnetBody = c.Body("Iman_Cuna_2002");
                var box = boxBody.GetComponent<Rigidbody>();
                var magnet = magnetBody.GetComponent<Rigidbody>();
                int boxId = checked((int)boxBody.Id.Value), magnetId = checked((int)magnetBody.Id.Value);
                Assert.That(boxBody.GetComponent<MagnetismBody>().IsAvailable, Is.True);
                Assert.That(magnetBody.GetComponent<MagnetismBody>().IsAvailable, Is.True);
                MagnetismSceneConfig config = c.One<MagnetismSceneConfig>();
                MagnetismSettings settings = config.Data.Settings;
                Assert.That(settings.PairForce, Is.EqualTo(300f));
                Assert.That(settings.Radius, Is.EqualTo(8f));
                Assert.That(settings.MaxForce, Is.EqualTo(450f));
                Assert.That(settings.MaxSpeed, Is.EqualTo(6f));
                var rules = new MagnetismRules(settings);
                var resolutions = new List<MagneticResolution>();
                rules.ResolveBatch(0, new[] {
                    new MagneticCommand(1, 1, boxId, MagneticAction.Charge, MagneticPolarity.Negative),
                    new MagneticCommand(1, 2, magnetId, MagneticAction.Charge, MagneticPolarity.Positive)
                }, new HashSet<int> { boxId, magnetId }, resolutions);
                Assert.That(resolutions.Select(r => r.Reason), Is.All.EqualTo(MagneticReason.Accepted));
                var motions = new List<MagneticMotion>();
                // No se inmoviliza el imán: sus 150 kg, rozamiento y cuna son los del montaje.
                for (int tick = 0; tick < 150; ++tick)
                {
                    Assert.That(rules.Step((ulong)tick, Delta, new[] { MagneticSample(boxId, box), MagneticSample(magnetId, magnet) },
                        config.Anchor.transform.position, config.Anchor.Polarity, motions, new HashSet<int>()), Is.True);
                    if (tick == 0)
                    {
                        Vector3 offset = magnet.position - box.position;
                        Vector3 expected = offset.normalized * (300f * (1f - offset.magnitude / 8f));
                        Assert.That(Vector3.Distance(motions.Single(m => m.Id == boxId).Force, expected), Is.LessThan(.001f));
                        Assert.That((motions[0].Force + motions[1].Force).magnitude, Is.LessThan(.001f));
                    }
                    foreach (var motion in motions)
                    {
                        Rigidbody target = motion.Id == boxId ? box : magnet;
                        target.linearVelocity = motion.Velocity;
                        target.WakeUp();
                    }
                    PhysicsApi.Simulate(Delta);
                }
                AssertSolved(c, 2002, new Vector3(-10.1f, 0f, 35f));
                Assert.That(box.position.z, Is.GreaterThan(35.8f), "La caja entra en la cuna norte.");
            });
        }

        [Test]
        public void Reto2002_ControlNegativo_EmpujeRechazaCienKilogramos()
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 2002);
                Assert.That(Apply(c.Body("Caja_Reto_2002"), c.Push, Vector3.left, false).Reason,
                    Is.EqualTo(ActionReason.ExcessiveMass));
                AssertClosedWhileSimulating(c, 2002, 150);
            });
        }

        [Test]
        public void Reto2003_EmpujeOchentaSobreQuinceKilogramos_AbrePaso()
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 2003);
                ManipulableBody box = c.Body("Caja_Reto_2003");
                float before = box.GetComponent<Rigidbody>().linearVelocity.x;
                Assert.That(Apply(box, c.Push, Vector3.left, false).Accepted, Is.True);
                Assert.That(box.GetComponent<Rigidbody>().linearVelocity.x - before, Is.EqualTo(-Mathf.Min(c.Push.Impulse / 15f, c.Push.MaxSpeed)).Within(.001f)); // D-063: 100 / 15 = 6,67
                Simulate(150);
                AssertSolved(c, 2003, new Vector3(-9.5f, 0f, 52.4f));
            });
        }

        [Test]
        public void Reto2003_ControlNegativo_CargaMagneticaSinParNoAbre()
        {
            WithScene(2, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 2003);
                var body = c.Body("Caja_Reto_2003");
                var box = body.GetComponent<Rigidbody>();
                int boxId = checked((int)body.Id.Value);
                var config = c.One<MagnetismSceneConfig>();
                var rules = new MagnetismRules(config.Data.Settings);
                var results = new List<MagneticResolution>();
                rules.ResolveBatch(0, new[] { new MagneticCommand(1, 1, boxId, MagneticAction.Charge) },
                    new HashSet<int> { boxId }, results);
                Assert.That(results.Single().Reason, Is.EqualTo(MagneticReason.Accepted));
                Assert.That(Vector3.Distance(box.position, config.Anchor.transform.position), Is.GreaterThan(config.Data.Settings.Radius));
                var motions = new List<MagneticMotion>();
                for (int tick = 0; tick < 150; ++tick)
                {
                    Assert.That(rules.Step((ulong)tick, Delta, new[] { MagneticSample(boxId, box) },
                        config.Anchor.transform.position, config.Anchor.Polarity, motions), Is.True);
                    Assert.That(motions.Single().Force, Is.EqualTo(Vector3.zero));
                    box.linearVelocity = motions.Single().Velocity;
                    PhysicsApi.Simulate(Delta);
                    Assert.That(Aperture(c, 2003).Width, Is.LessThan(RequiredWidth));
                }
            });
        }

        [Test]
        public void Reto3002_WindRulesIntegraOchoDuranteTresSegundos_ConTopeSeis_YAbrePaso()
        {
            WithScene(3, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 3002);
                var body = c.Body("Caja_Reto_3002");
                var box = body.GetComponent<Rigidbody>();
                var wind = body.GetComponent<WindBody>();
                Assert.That(wind.IsAvailable, Is.True);
                int boxId = checked((int)body.Id.Value);
                ulong bodyEpoch = wind.Epoch;
                WindSettings settings = c.One<WindSceneConfig>().Data.Settings;
                Assert.That(settings.Acceleration, Is.EqualTo(8f));
                Assert.That(settings.Duration, Is.EqualTo(3f));
                Assert.That(settings.MaxHorizontalSpeed, Is.EqualTo(6f));
                Assert.That(settings.MaxMass, Is.EqualTo(80f));
                Assert.That(WindSettings.SecondsToTicks(settings.Duration, Delta), Is.EqualTo(150));
                var rules = new WindRules(settings);
                rules.SetPlayerGeneration(1, 1);
                var results = new List<WindResolution>();
                var motions = new List<WindMotion>();
                for (int tick = 0; tick <= 150; ++tick)
                {
                    WindCommand[] commands = tick == 0 ? new[] { new WindCommand(1, 1, 1, 1, boxId, bodyEpoch, Vector3.right) }
                        : Array.Empty<WindCommand>();
                    Assert.That(rules.Step((ulong)tick, Delta, commands,
                        new[] { new WindBodySample(boxId, bodyEpoch, box.linearVelocity, box.mass) }, results, motions), Is.True);
                    if (tick == 0) Assert.That(results.Single().Reason, Is.EqualTo(WindReason.Accepted));
                    if (tick == 150)
                    {
                        Assert.That(motions, Is.Empty, "El intervalo acaba exactamente a los 3 s.");
                        Assert.That(rules.Currents, Is.Empty);
                        break;
                    }
                    var motion = motions.Single();
                    Assert.That(motion.Acceleration, Is.EqualTo(Vector3.right * 8f));
                    Assert.That(new Vector2(motion.Velocity.x, motion.Velocity.z).magnitude, Is.LessThanOrEqualTo(6.0001f));
                    Assert.That(motion.Velocity.y, Is.EqualTo(box.linearVelocity.y));
                    box.linearVelocity = motion.Velocity;
                    box.WakeUp();
                    PhysicsApi.Simulate(Delta);
                }
                AssertSolved(c, 3002, new Vector3(10.1f, 0f, 20.9f));
                Assert.That(box.GetComponent<Collider>().bounds.min.x, Is.GreaterThan(9.3f));
            });
        }

        [Test]
        public void Reto3002_ControlNegativo_EmpujeDeUnMetroPorSegundoNoAbre()
        {
            WithScene(3, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, 3002);
                ManipulableBody body = c.Body("Caja_Reto_3002");
                Rigidbody box = body.GetComponent<Rigidbody>();
                float velocity = box.linearVelocity.x;
                Assert.That(Apply(body, c.Push, Vector3.right, false).Accepted, Is.True);
                Assert.That(box.linearVelocity.x - velocity, Is.EqualTo(c.Push.Impulse / 80f).Within(.001f)); // D-063: 1,25 m/s (antes 1)
                AssertClosedWhileSimulating(c, 3002, 150);
            });
        }

        [TestCase(2002), TestCase(3002)]
        public void Regresion_GravedadNoSustituyeMagnetismoOViento(int id)
        {
            WithScene(id / 1000, c =>
            {
                c.ActivateOffline();
                using var registry = c.RegisterBodies();
                Settle(c, id);
                var body = c.Body("Caja_Reto_" + id);
                Assert.That(Apply(body, c.Gravity, Vector3.up, true).Reason, Is.EqualTo(ActionReason.MissingCapability));
                Assert.That(body.HasGravityEffect, Is.False);
                Assert.That(body.GetComponent<Rigidbody>().useGravity, Is.True);
                AssertClosedWhileSimulating(c, id, 150);
            });
        }

        private static ManipulationResult Apply(ManipulableBody body, AbilityData data, Vector3 direction, bool gravity)
        {
            Assert.That(body.Id.IsValid, Is.True, "Registrar el cuerpo antes de llamar a la implementación real.");
            Assert.That(data.IsValid, Is.True);
            var query = new TargetQuery(body.transform.position - direction * 2f, direction, data.Range, data.Capability);
            var manipulation = new ValidatedManipulation(new CommandId(new PlayerId(1), 1, 1), body.Id,
                query, body.transform.position, data.Impulse, data.MaxSpeed, data.MaxMass, 0,
                duration: data.Duration, gravityFactor: data.GravityFactor, maxRiseSpeed: data.MaxRiseSpeed,
                additionalDamping: data.AdditionalDamping, referenceMass: data.ReferenceMass, minRiseScale: data.MinRiseScale);
            return (ManipulationResult)typeof(ManipulableBody).GetMethod(gravity ? "ApplyGravity" : "ApplyPush", InstanceFlags)
                .Invoke(body, new object[] { manipulation });
        }

        private static MagneticBodySample MagneticSample(int id, Rigidbody body)
            => new MagneticBodySample(id, body.position, body.linearVelocity, body.mass);

        private static void Settle(Context c, int id)
        {
            Assert.That(Aperture(c, id).Width, Is.LessThan(RequiredWidth), "Montaje inicial cerrado.");
            Simulate(25);
            Assert.That(Aperture(c, id).Width, Is.LessThan(RequiredWidth), "En reposo no debe abrirse solo.");
        }
        private static void Simulate(int ticks)
        {
            for (int tick = 0; tick < ticks; ++tick) PhysicsApi.Simulate(Delta);
            PhysicsApi.SyncTransforms();
        }

        private static void AssertClosedWhileSimulating(Context c, int id, int ticks)
        {
            Assert.That(Aperture(c, id).Width, Is.LessThan(RequiredWidth));
            for (int tick = 0; tick < ticks; ++tick)
            {
                PhysicsApi.Simulate(Delta);
                Assert.That(Aperture(c, id).Width, Is.LessThan(RequiredWidth), "Se abrió en el tick " + tick);
            }
        }

        private static void AssertSolved(Context c, int id, Vector3 feet)
        {
            PhysicsApi.SyncTransforms();
            var aperture = Aperture(c, id);
            Assert.That(aperture.Width, Is.GreaterThanOrEqualTo(RequiredWidth), "Hueco libre con altura de jugador completa.");
            Assert.That(CapsuleFree(c, new Vector3(aperture.X, aperture.Floor + .02f, aperture.MidZ), RequiredWidth / 2f), Is.True,
                "Una cápsula de 0,8 m de diámetro debe caber en la abertura.");
            Assert.That(CapsuleFree(c, feet + Vector3.up * .02f, c.Player.radius), Is.True, "Pose de recogida despejada.");
            Assert.That(TargetPoints(c, id).Any(p => HitsPart(c, id, feet + c.EyeOffset, p)), Is.True,
                "Después del reto al menos un rayo de 2,5 m debe alcanzar el sólido real de la parte.");
        }

        // Unión de intervalos sólidos en el plano de la puerta, durante toda la altura del jugador.
        // Los límites proceden de colliders, no de las posiciones finales narradas en el informe.
        private static Opening Aperture(Context c, int id)
        {
            PhysicsApi.SyncTransforms();
            float x, floor = 0f, minZ, maxZ;
            if (id == 1003)
            {
                Bounds shelf = c.Child(id, "Repisa").bounds;
                x = 8.45f; floor = shelf.max.y;
                minZ = c.Child(id, "Baranda").bounds.max.z;
                maxZ = c.Named("Z2Z3_C").GetComponent<Collider>().bounds.min.z;
            }
            else if (id == 2002)
            {
                x = -8.65f;
                minZ = c.Child(id, "Muro_Sur").bounds.max.z;
                maxZ = c.Child(id, "Muro_Norte_Fondo").bounds.min.z;
            }
            else
            {
                x = id == 2003 ? -8.65f : 9.15f;
                string side = id == 2003 ? "Sala_Este_" : "Sala_Oeste_";
                minZ = c.Child(id, side + "Sur").bounds.max.z;
                maxZ = c.Child(id, side + "Norte").bounds.min.z;
            }
            Assert.That(maxZ - minZ, Is.GreaterThanOrEqualTo(RequiredWidth));
            var blocked = new List<Vector2>();
            foreach (Collider collider in c.Solids())
            {
                Bounds b = collider.bounds;
                if (b.min.x >= x + .01f || b.max.x <= x - .01f || b.max.y <= floor + .01f
                    || b.min.y >= floor + c.Player.height || b.max.z <= minZ + .001f || b.min.z >= maxZ - .001f) continue;
                blocked.Add(new Vector2(Mathf.Max(minZ, b.min.z), Mathf.Min(maxZ, b.max.z)));
            }
            float cursor = minZ, width = 0, mid = (minZ + maxZ) / 2f;
            foreach (Vector2 interval in blocked.OrderBy(b => b.x).Concat(new[] { new Vector2(maxZ, maxZ) }))
            {
                if (interval.x - cursor > width) { width = interval.x - cursor; mid = (interval.x + cursor) / 2f; }
                cursor = Mathf.Max(cursor, interval.y);
            }
            return new Opening(x, floor, width, mid);
        }

        private readonly struct Opening
        {
            public readonly float X, Floor, Width, MidZ;
            public Opening(float x, float floor, float width, float midZ) { X = x; Floor = floor; Width = width; MidZ = midZ; }
        }

        private static void AssertExteriorRays(Context c, int id)
        {
            Bounds box = c.Body("Caja_Reto_" + id).GetComponent<Collider>().bounds;
            Bounds region = new Bounds(c.Named("Parte_" + id).position, new Vector3(9f, 0, 9f));
            Vector3[] targets = TargetPoints(c, id).ToArray();
            Assert.That(targets.Length, Is.GreaterThanOrEqualTo(27), "Muestrear el collider real de la parte.");
            int poses = 0, nearbyRays = 0;
            for (float x = region.min.x; x <= region.max.x; x += .25f)
                for (float z = region.min.z; z <= region.max.z; z += .25f)
                {
                    // Exterior accesible antes de resolver; excluye la sala/repisa que la caja protege.
                    bool exterior = id == 1003 ? x <= box.min.x - c.Player.radius || z <= 35.55f || z >= 38.35f || x >= 12.35f
                        : id == 2002 ? x >= box.max.x + c.Player.radius || z <= 33.55f || z >= 38.05f || x <= -12.35f
                        : id == 2003 ? x >= box.max.x + c.Player.radius || z <= 50.85f || z >= 56.35f || x <= -12.35f
                        : x <= box.min.x - c.Player.radius || z <= 17.95f || z >= 21.9f || x >= 12.35f;
                    if (!exterior) continue;
                    float startHeight = id == 1003 ? 1.9f : .35f;
                    if (!PhysicsApi.Raycast(new Vector3(x, startHeight, z), Vector3.down, out RaycastHit floor,
                        startHeight + .05f, c.RayMask, QueryTriggerInteraction.Ignore) || floor.normal.y < .9f) continue;
                    Vector3 feet = floor.point + Vector3.up * .02f;
                    if (!CapsuleFree(c, feet, c.Player.radius)) continue;
                    ++poses;
                    // Siete alturas: 0; 0,2; ...; 1,2 m sobre el suelo/peldaño.
                    for (int jump = 0; jump <= 6; ++jump)
                    {
                        Vector3 origin = feet + c.EyeOffset + Vector3.up * (c.Movement.JumpHeight * jump / 6f);
                        foreach (Vector3 target in targets)
                        {
                            if (Vector3.Distance(origin, target) <= Reach + .05f) ++nearbyRays;
                            Assert.That(HitsPart(c, id, origin, target), Is.False,
                                "Recogida sin resolver " + id + ": cámara=" + origin.ToString("F3") + ", objetivo=" + target.ToString("F3"));
                        }
                    }
                }
            Assert.That(poses, Is.GreaterThan(10), "El muestreo necesita suelo exterior y poses libres.");
            if (id == 1003)
            {
                Assert.That(targets.Any(p => Vector3.Distance(new Vector3(11f, 2.8f, 34f), p) <= Reach), Is.True,
                    "La regresión de la baranda debe probar oclusión dentro del alcance de E.");
                foreach (Vector3 target in targets)
                    Assert.That(HitsPart(c, id, new Vector3(11f, 2.8f, 34f), target), Is.False,
                        "Regresión exacta: salto al sur de la baranda de ee35c03.");
            }
            TestContext.WriteLine(id + ": " + poses + " poses exteriores, " + nearbyRays + " rayos próximos al alcance.");
        }

        private static IEnumerable<Vector3> TargetPoints(Context c, int id)
        {
            foreach (Collider collider in c.Named("Parte_" + id).GetComponentsInChildren<Collider>())
            {
                Assert.That(collider.enabled && !collider.isTrigger, Is.True);
                Assert.That(c.RayMask & (1 << collider.gameObject.layer), Is.Not.Zero, "La máscara de E debe incluir la parte.");
                Bounds b = collider.bounds;
                // Centro, caras, aristas y esquinas, ligeramente dentro del sólido.
                foreach (float x in new[] { b.min.x + .005f, b.center.x, b.max.x - .005f })
                    foreach (float y in new[] { b.min.y + .005f, b.center.y, b.max.y - .005f })
                        foreach (float z in new[] { b.min.z + .005f, b.center.z, b.max.z - .005f })
                            yield return new Vector3(x, y, z);
            }
        }

        private static bool HitsPart(Context c, int id, Vector3 origin, Vector3 target)
        {
            Vector3 direction = target - origin;
            return direction.sqrMagnitude > .000001f && PhysicsApi.Raycast(origin, direction.normalized,
                out RaycastHit hit, Reach, c.RayMask, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.IsChildOf(c.Named("Parte_" + id));
        }

        private static bool CapsuleFree(Context c, Vector3 feet, float radius)
        {
            var low = feet + Vector3.up * radius;
            var high = feet + Vector3.up * (c.Player.height - radius);
            return !PhysicsApi.OverlapCapsule(low, high, radius, ~0, QueryTriggerInteraction.Ignore)
                .Any(col => c.IsSolid(col));
        }

        private static void AssertSuffix(IEnumerable<Component> components, string[] names)
        {
            Component[] values = components.ToArray();
            Assert.That(values, Is.All.Not.Null);
            Assert.That(values.Distinct().Count(), Is.EqualTo(values.Length), "Sin registros duplicados.");
            Assert.That(values.Skip(values.Length - names.Length).Select(b => b.name), Is.EqualTo(names));
            Assert.That(values.Take(values.Length - names.Length).Any(b => names.Contains(b.name)), Is.False);
        }

        private static void AssertMaterial(PhysicsMaterial material, float staticFriction, float dynamicFriction)
        {
            Assert.That(material.staticFriction, Is.EqualTo(staticFriction).Within(.00001f));
            Assert.That(material.dynamicFriction, Is.EqualTo(dynamicFriction).Within(.00001f));
            Assert.That(material.bounciness, Is.Zero);
            Assert.That(material.frictionCombine, Is.EqualTo(PhysicsMaterialCombine.Minimum));
        }

        private static void AssertCopiedTemplate(Context c, int index, ManipulableBody template, PhysicsMaterial expected)
        {
            var clone = new GameObject("D058_Test_CopiaCatalogo");
            try
            {
                var collider = clone.AddComponent<BoxCollider>();
                collider.enabled = false;
                collider.sharedMaterial = Load<PhysicsMaterial>(SliderPath); // Comprueba también sobrescritura con null.
                Rigidbody rb = clone.AddComponent<Rigidbody>();
                var body = clone.AddComponent<ManipulableBody>();
                Assert.That((bool)c.Layout.GetType().GetMethod("TryApplyBody").Invoke(c.Layout, new object[] { index, body }), Is.True);
                Assert.That(rb.mass, Is.EqualTo(template.GetComponent<Rigidbody>().mass));
                Assert.That(body.Data, Is.SameAs(template.Data));
                Assert.That(clone.transform.lossyScale, Is.EqualTo(template.transform.lossyScale));
                Assert.That(collider.sharedMaterial, Is.EqualTo(expected));
            }
            finally { Object.DestroyImmediate(clone); }
        }

        private static object Entry(object entry, string field) => entry.GetType().GetField(field).GetValue(entry);
        private static Object Reference(Object component, string field)
        {
            using var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(field);
            Assert.That(property, Is.Not.Null, component.name + "." + field);
            return property.objectReferenceValue;
        }
        private static Component[] References(Object component, string field)
        {
            using var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.FindProperty(field);
            Assert.That(property, Is.Not.Null, component.name + "." + field);
            return Enumerable.Range(0, property.arraySize)
                .Select(i => (Component)property.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }
        private static T Load<T>(string path) where T : Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);
            return asset;
        }

        private static void WithScene(int level, Action<Context> test)
        {
            // OpenScene Single descarga assets y descarta cambios: preservar solo un estado limpio.
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                Scene existing = SceneManager.GetSceneAt(i);
                // La escena sin título del Test Runner no es trabajo del usuario; solo se protege una escena guardada con cambios.
                if (existing.isDirty && !string.IsNullOrEmpty(existing.path))
                    Assert.Inconclusive("Ejecutar con escenas guardadas y sin cambios, o una escena vacía: no se descarta trabajo del Editor.");
            }
            SceneSetup[] previousSetup = EditorSceneManager.GetSceneManagerSetup();
            SimulationMode previousMode = PhysicsApi.simulationMode;
            string name = level == 1 ? "N1_Experimento_D058" : level == 2 ? "N2_CampoMagnetico_D058" : "N3_AccesoNucleo_D058";
            string path = SceneFolder + name + ".unity";
            bool opened = false;
            try
            {
                PhysicsApi.simulationMode = SimulationMode.Script;
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                opened = true;
                // Cargar SO/materiales solo DESPUÉS de OpenScene; no mantener referencias entre casos.
                test(new Context(scene));
            }
            finally
            {
                try
                {
                    if (opened) EditorSceneManager.OpenScene(path, OpenSceneMode.Single); // Reabrir SIN guardar la simulación.
                }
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
            private readonly Scene _scene;
            private readonly Transform[] _transforms;
            private readonly MonoBehaviour[] _components;
            private readonly Collider[] _colliders;
            public readonly Component Targets, Layout;
            public readonly CharacterController Player;
            public readonly PlayerMovementData Movement;
            public readonly AbilityData Push, Gravity;
            public readonly Vector3 EyeOffset;
            public readonly int RayMask;

            public Context(Scene scene)
            {
                _scene = scene;
                _transforms = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                _components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).Where(c => c).ToArray();
                _colliders = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Collider>(true)).ToArray();
                Targets = Type("Fracture.Offline.OfflineTargetComposition");
                Layout = Type("Fracture.Networking.FusionAdapter.NetWorldLayout");
                Player = Named("Jugador").GetComponent<CharacterController>();
                Movement = (PlayerMovementData)Reference(Player.GetComponent<FpsMotor>(), "_movementData");
                Push = (AbilityData)Reference(Targets, "_ability");
                Gravity = (AbilityData)Reference(Targets, "_gravityAbility");
                Assert.That(Push, Is.SameAs(Load<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset")));
                Assert.That(Gravity, Is.SameAs(Load<AbilityData>("Assets/_SO/Gameplay/AbilityData_Gravedad.asset")));
                Assert.That(Push.Impulse, Is.EqualTo(100f));
                Assert.That(Push.MaxSpeed, Is.EqualTo(8f)); // D-063: menos «como papel»
                Assert.That(Push.MaxMass, Is.EqualTo(80f));
                Assert.That(Gravity.MaxMass, Is.EqualTo(100f));
                Assert.That(Gravity.MaxRiseSpeed, Is.EqualTo(.5f));
                Assert.That(Gravity.Duration, Is.EqualTo(5f));
                Assert.That(Gravity.GravityFactor, Is.EqualTo(-.15f));
                Assert.That(Gravity.ReferenceMass, Is.EqualTo(25f));
                Assert.That(Gravity.MinRiseScale, Is.EqualTo(.25f));
                Assert.That(Gravity.AdditionalDamping, Is.EqualTo(.8f));
                Assert.That(Movement.JumpHeight, Is.EqualTo(1.2f));
                Assert.That(Player.height, Is.EqualTo(1.8f));
                Assert.That(Player.radius, Is.EqualTo(.35f));
                Camera camera = Player.GetComponentsInChildren<Camera>(true).Single();
                EyeOffset = camera.transform.position - Player.transform.position;
                Assert.That(Vector3.Distance(EyeOffset, Vector3.up * 1.6f), Is.LessThan(.001f));
                var driver = Type("Fracture.Offline.OfflineSimulationDriver");
                Assert.That(((InteractionData)Reference(driver, "_interactionData")).Range, Is.EqualTo(Reach));
                var world = (RaycastInteractionWorld)Reference(driver, "_interactionWorld");
                using var serialized = new SerializedObject(world);
                RayMask = serialized.FindProperty("_occlusionMask").intValue;
                Assert.That(RayMask, Is.Not.Zero);
            }

            public Transform Named(string name) => _transforms.Single(t => t.name == name);
            public T One<T>() where T : MonoBehaviour => _components.OfType<T>().Single();
            public Component Type(string name) => _components.Single(c => c.GetType().FullName == name);
            public ManipulableBody Body(string name) => Named(name).GetComponent<ManipulableBody>();
            public Collider Child(int id, string name) => Named("Reto_" + id + "_D058")
                .GetComponentsInChildren<Collider>(true).Single(col => col.name == name);
            public bool IsSolid(Collider collider) => collider && collider.enabled && collider.gameObject.activeInHierarchy
                && collider.gameObject.scene == _scene && !collider.isTrigger && !collider.transform.IsChildOf(Player.transform);
            public IEnumerable<Collider> Solids() => _colliders.Where(IsSolid);

            public void ActivateOffline()
            {
                Named("Composicion_Red").gameObject.SetActive(false);
                Named("Composicion_Offline").gameObject.SetActive(true);
                Assert.That(Player.gameObject.activeInHierarchy, Is.True);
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
    }
}
