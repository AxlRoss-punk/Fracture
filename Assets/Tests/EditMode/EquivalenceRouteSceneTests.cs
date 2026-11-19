using System.Linq;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using Fracture.QA;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>LOS real del YAML de N1; no sustituye la prueba de recorrido/IA en build.</summary>
    public sealed class EquivalenceRouteSceneTests
    {
        [TestCase(.35f, 1.8f), TestCase(.5f, 2f)]
        public void ContinuousT1SegmentsClearStaticWallsWithBothCapsules(float radius, float height)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                UnityEngine.Physics.SyncTransforms();
                Vector3 start = new Vector3(-2, 0, 3);
                foreach (var leg in EquivalenceSequence.Plan("T1"))
                    foreach (Vector3 end in EquivalenceContinuousRoute.Waypoints(leg.Name))
                    {
                        Vector3 delta = end - start;
                        // 8 cm de margen lateral sobre las dos cápsulas, sin tocar el suelo.
                        float sweepRadius = radius + .08f;
                        Vector3 bottom = start + Vector3.up * (sweepRadius + .08f);
                        Vector3 top = start + Vector3.up * (height - sweepRadius + .08f);
                        foreach (var hit in UnityEngine.Physics.CapsuleCastAll(bottom, top, sweepRadius,
                            delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider.GetComponentInParent<ManipulableBody>()
                                || hit.collider.GetComponentInParent<CharacterController>()
                                || hit.collider.name == "Compuerta") continue;
                            Assert.Fail(leg.Name + ": " + start + " -> " + end + " bloqueado por " + hit.collider.name);
                        }
                        start = end;
                    }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase("C2_impacto", "Caja_03"), TestCase("C3", "Caja_01")]
        public void ContinuousShotHasLineOfSightToUnmovedBoxFromGround(string stage, string boxName)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var body = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == boxName);
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                foreach (float eyeHeight in new[] { 1.65f, 1.68f })
                {
                    Vector3 origin = EquivalenceContinuousRoute.Waypoints(stage).Last() + Vector3.up * eyeHeight;
                    Vector3 direction = body.GetComponentInChildren<Collider>().bounds.center - origin;
                    Assert.That(UnityEngine.Physics.Raycast(origin, direction.normalized, out var hit, 10,
                        ~0, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(hit.collider.GetComponentInParent<ManipulableBody>(), Is.SameAs(body));
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase("T1", "C2_impacto", "Caja_03")]
        [TestCase("T12a", "C2_impacto", "Caja_03")]
        [TestCase("T1", "C3", "Caja_01")]
        [TestCase("T3", "C3_gravedad", "Caja_01")]
        public void ShotFromPlanReachesBoxBeforeWallsWithinNormalRange(string scenario, string stage, string boxName)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var body = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == boxName);
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                var leg = EquivalenceSequence.Plan(scenario).Single(l => l.Name == stage);
                var collider = body.GetComponentInChildren<Collider>();
                if (stage == "C2_impacto")
                {
                    Vector3 center = EquivalenceSequence.ImpactBoxCenter;
                    center.y = collider.bounds.extents.y;
                    body.GetComponent<Rigidbody>().position = center;
                    body.transform.position = center;
                    UnityEngine.Physics.SyncTransforms();
                }
                Vector3 origin = leg.Feet + Vector3.up * 1.6f;
                Vector3 direction = collider.bounds.center - origin;
                Assert.That(direction.magnitude, Is.LessThanOrEqualTo(10));
                Assert.That(UnityEngine.Physics.Raycast(origin, direction.normalized, out var hit, 10,
                    ~0, QueryTriggerInteraction.Ignore), Is.True);
                Assert.That(hit.collider.GetComponentInParent<ManipulableBody>(), Is.SameAs(body),
                    "El primer sólido debe ser la caja; no ampliar alcance ni ignorar paredes.");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase(false), TestCase(true)]
        public void ContinuousS1ObservedChaseInterceptSweepsSerializedStaticsAndSeesProxyBox(bool proxy)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var bodies = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var body = bodies.Single(b => b.name == "Caja_03");
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var rb = body.GetComponent<Rigidbody>();
                rb.isKinematic = proxy;
                rb.detectCollisions = !proxy;
                UnityEngine.Physics.SyncTransforms();
                var collider = body.GetComponentInChildren<BoxCollider>();
                var box = EquivalenceShotGeometry.BoxBounds(collider);
                EquivalenceImpactReplayTests.ObserveRelease(proxy, out var feet, out var position, out var velocity);
                var aim = EquivalenceContinuousRoute.AimPoint("C2_impacto", box);
                var statics = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                    .Where(c => c.enabled && !c.isTrigger && !c.attachedRigidbody && !(c is CharacterController)).ToArray();
                Assert.That(statics.Any(c => c.name == "Muro_Cobertura"), Is.True);
                Assert.That(box.center, Is.EqualTo(new Vector3(-.25f, .5f, 24)), "Usar la caja serializada, sin recolocarla.");
                var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                Assert.That(push && push.IsValid, Is.True);
                float speed = Mathf.Min(push.Impulse / rb.mass, push.MaxSpeed);
                Assert.That(rb.mass, Is.EqualTo(10));
                Assert.That(speed, Is.EqualTo(8), "Push: min(80 N·s / 10 kg, 12 m/s).");
                var s1 = Object.FindObjectsByType<SentinelController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .OrderBy(s => s.transform.position.z).First();
                Assert.That(s1.Data.ChaseSpeed, Is.EqualTo(3.8f));
                var obstacle = EquivalenceShotGeometry.ObservedBounds(s1.GetComponentInChildren<Collider>());
                float corridor = Mathf.Min(box.extents.x, box.extents.z) + Mathf.Min(obstacle.extents.x, obstacle.extents.z);
                Assert.That(corridor, Is.EqualTo(.95f).Within(.001f));
                // Pose anterior al tick ready del replay, incluida la desviación por evitación.
                Assert.That(EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                    box.center, feet, speed, corridor, .3f, EquivalenceContinuousRoute.ImpactFlightLimit, out var end, aim,
                    EquivalenceContinuousRoute.ImpactContactMargin), Is.True);
                Assert.That(EquivalenceShotGeometry.ClearSweep(box, end, statics.Select(c => c.bounds), out int blocked), Is.True,
                    "El volumen completo de la caja hasta la intercepción no puede cruzar sólidos estáticos.");
                Assert.That(blocked, Is.EqualTo(-1));
                Vector3 flight = end - box.center;
                foreach (var hit in UnityEngine.Physics.BoxCastAll(box.center, box.extents, flight.normalized,
                    Quaternion.identity, flight.magnitude, ~0, QueryTriggerInteraction.Ignore))
                    if (statics.Contains(hit.collider) && hit.collider.bounds.max.y > box.min.y)
                        Assert.Fail("Barrido PhysX caja→intercepción: " + hit.collider.name);
                // Control negativo: este rumbo cruza el muro real, que está al SUR de la caja.
                Assert.That(EquivalenceShotGeometry.ClearSweep(box, box.center + Vector3.back * 4,
                    statics.Select(c => c.bounds)), Is.False);
                var boxes = bodies.Select(b => b.GetComponentInChildren<BoxCollider>()).ToArray();
                foreach (float height in new[] { 1.65f, 1.68f })
                {
                    Vector3 eye = feet + Vector3.up * height;
                    Assert.That(EquivalenceShotGeometry.Visible(eye, 10, collider, boxes, out var hiddenBy, aim), Is.True,
                        hiddenBy ? hiddenBy.name : "rango/rayo");
                    Assert.That(hiddenBy, Is.Null);
                    Assert.That(aim.x - box.min.x, Is.EqualTo(.0625f).Within(.001f));
                    Vector3 launch = PushRules.ImpulseDirection(aim - eye);
                    Assert.That(launch.y, Is.Zero);
                    Assert.That(launch.x, Is.LessThan(-.5f), "Dirigir la caja hacia la desviación oeste observada.");
                    Assert.That(launch.z, Is.GreaterThan(.8f));
                    // Oráculo independiente: velocidades inicial/intermedias/mitad y retardo
                    // cuantizado. La separación queda 0,30 m dentro del radio 0,95, sin paredes.
                    foreach (float fraction in new[] { .5f, .625f, .75f, .875f, 1f })
                    foreach (float delay in new[] { .3f, .32f })
                    {
                        Vector3 offset = position + velocity * delay - box.center; offset.y = 0;
                        Vector3 relative = velocity - launch * (speed * fraction);
                        float time = -Vector3.Dot(offset, relative) / relative.sqrMagnitude;
                        Assert.That(time, Is.InRange(0, EquivalenceContinuousRoute.ImpactFlightLimit));
                        Assert.That((offset + relative * time).magnitude,
                            Is.LessThanOrEqualTo(corridor - .3f));
                        Assert.That(EquivalenceShotGeometry.ClearSweep(box, box.center + launch * (speed * fraction * time),
                            statics.Select(c => c.bounds)), Is.True);
                        Assert.That(EquivalenceContinuousRoute.Horizontal(position + velocity * (delay + time) - feet),
                            Is.GreaterThan(s1.Data.CatchDistance));
                    }
                    if (proxy)
                    {
                        bool hitBox = UnityEngine.Physics.Raycast(eye, (aim - eye).normalized, out var hit,
                            10, ~0, QueryTriggerInteraction.Ignore) && hit.collider == collider;
                        Assert.That(hitBox, Is.False, "Reproducir el predicado físico que bloqueaba al cliente.");
                    }
                }
                // Acceso desde el refugio con ambas cápsulas y las cajas SIN mover.
                foreach (float radius in new[] { .35f, .5f })
                {
                    Vector3 start = new Vector3(-9.75f, 0, 19);
                    float sweepRadius = radius + .08f;
                    float height = radius == .5f ? 2 : 1.8f;
                    foreach (var endPoint in EquivalenceContinuousRoute.Waypoints("C2_impacto"))
                    {
                        Vector3 delta = endPoint - start;
                        foreach (var hit in UnityEngine.Physics.CapsuleCastAll(start + Vector3.up * (sweepRadius + .08f),
                            start + Vector3.up * (height - sweepRadius + .08f), sweepRadius,
                            delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                            if (!(hit.collider is CharacterController)) Assert.Fail("Acceso al tiro: " + hit.collider.name);
                        start = endPoint;
                    }
                }
                Assert.That(rb.detectCollisions, Is.EqualTo(!proxy), "Observar no puede activar física del cliente.");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase(.019999992102384567f, false), TestCase(1f / 64, true)]
        public void SerializedCrateNormalPushReachesObservedChaseBeforeLosingImpactMomentum(float dt, bool client)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            var previousMode = UnityEngine.Physics.simulationMode;
            var registry = new ManipulationRegistry();
            try
            {
                UnityEngine.Physics.simulationMode = SimulationMode.Script;
                var body = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == "Caja_03");
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var rb = body.GetComponent<Rigidbody>();
                var collider = body.GetComponentInChildren<BoxCollider>();
                var box = EquivalenceShotGeometry.BoxBounds(collider);
                Assert.That(box.center, Is.EqualTo(new Vector3(-.25f, .5f, 24)), "No recolocar la caja natural.");
                var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                var data = AssetDatabase.LoadAssetAtPath<SentinelData>("Assets/_SO/AI/SentinelData_Default.asset");
                EquivalenceImpactReplayTests.ObserveRelease(client, out var feet, out var release, out var velocity);
                Vector3 eye = feet + Vector3.up * 1.68f;
                registry.Register(body);
                var world = new GameObject("QA_rayo_normal").AddComponent<RaycastManipulationWorld>();
                var serializedWorld = new SerializedObject(world);
                serializedWorld.FindProperty("_targetLayers").intValue = 1 << collider.gameObject.layer;
                serializedWorld.ApplyModifiedPropertiesWithoutUndo();
                world.Initialize(registry);
                UnityEngine.Physics.SyncTransforms();
                var service = new AbilityService(new PlayerId(1), world, push);
                Vector3 aim = EquivalenceContinuousRoute.AimPoint("C2_impacto", box) - eye;
                var request = new AbilityRequest(new CommandId(new PlayerId(1), 1, 1), AbilityKind.Push, aim.normalized);
                Assert.That(service.Simulate(request, eye, aim.normalized, new SimulationStep(1, dt, 0)).Accepted, Is.True);
                Assert.That(rb.linearVelocity.magnitude, Is.EqualTo(Mathf.Min(push.Impulse / rb.mass, push.MaxSpeed)).Within(.001f));
                Assert.That(Vector3.Distance(rb.linearVelocity.normalized, PushRules.ImpulseDirection(aim)), Is.LessThan(.001f));
                Assert.That(rb.linearVelocity.normalized.x, Is.LessThan(-.5f));
                // S1 observado desviándose al oeste; no se modifica su IA/collider.
                // La caja sí conserva suelo, fricción, masa y colliders serializados en PhysX.
                float shotDelay = (float)(System.Math.Ceiling((.3 - 1e-7) / dt) * dt);
                Vector3 sentinel = release + velocity * shotDelay;
                bool contact = false;
                for (float time = dt; time <= EquivalenceContinuousRoute.ImpactFlightLimit; time += dt)
                {
                    UnityEngine.Physics.Simulate(dt);
                    Vector3 separation = sentinel + velocity * time
                        - EquivalenceShotGeometry.BoxBounds(collider).center;
                    separation.y = 0;
                    if (separation.magnitude > .95f - EquivalenceContinuousRoute.ImpactContactMargin) continue;
                    contact = true;
                    Vector3 normal = separation.normalized;
                    Assert.That(Vector3.Dot(rb.linearVelocity, normal) * rb.mass, Is.GreaterThanOrEqualTo(data.ImpactMinMomentum),
                        "Una intercepción sin momento suficiente no demuestra neutralización.");
                    break;
                }
                Assert.That(contact, Is.True, "El empuje normal debe alcanzar el corredor con margen antes de 0,25 s.");
            }
            finally
            {
                registry.Dispose();
                UnityEngine.Physics.simulationMode = previousMode;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [TestCase(.019999992102384567f, 0f, -2.4107489586f, 0)] // Fixture original Offline
        [TestCase(1f / 64, 0f, -2.4107489586f, 0)] // Fixture original Host (fallaba en fix9f)
        [TestCase(1f / 64, .103f, -2.4107489586f, 0)] // Fixture original cliente, con desfase fix9e
        [TestCase(.019999992102384567f, 0f, -2.3605744839f, 0)] // Apertura real Offline fix9f, tick 3520
        [TestCase(1f / 64, 0f, -2.4328911304f, 0)] // Apertura Host fix9g sobre captura fix9f, tick 5561
        [TestCase(.019999992102384567f, 0f, -2.4393150806f, 1)] // fix9g Offline: bifurcar antes del Push fallido 3562
        [TestCase(1f / 64, 0f, -2.4326190948f, 2)] // fix9g Host: conservar el contacto bueno 5623
        public void C3TwoNormalPushesReachImpactMomentumWithSerializedFloorAndMovingCapsule(float dt, float snapshotAge, float releaseX,
            int frozen)
            => SimulateC3Pushes(dt, snapshotAge, releaseX, frozen, false);

        [TestCase(.019999992102384567f, 0f, -2.4393150806f)]
        [TestCase(1f / 64, 0f, -2.4326190948f)]
        [TestCase(1f / 64, .103f, -2.4107489586f)]
        public void C3CenteredPreparationReachesRealImpactInOfflineHostAndClient(float dt, float snapshotAge, float releaseX)
            => SimulateC3Pushes(dt, snapshotAge, releaseX, 0, true);

        private static void SimulateC3Pushes(float dt, float snapshotAge, float releaseX, int frozen, bool centered)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            var previousMode = UnityEngine.Physics.simulationMode;
            var registry = new ManipulationRegistry();
            try
            {
                UnityEngine.Physics.simulationMode = SimulationMode.Script;
                var bodies = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var body = bodies.Single(b => b.name == "Caja_01");
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var rb = body.GetComponent<Rigidbody>();
                var collider = body.GetComponentInChildren<BoxCollider>();
                var box = EquivalenceShotGeometry.BoxBounds(collider);
                var sentinel = Object.FindObjectsByType<SentinelController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .OrderBy(s => s.transform.position.z).Last();
                var data = sentinel.Data;
                sentinel.enabled = false;
                sentinel.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
                for (Transform parent = sentinel.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var targetBody = sentinel.GetComponent<Rigidbody>(); targetBody.isKinematic = true;
                var targetCollider = sentinel.GetComponentInChildren<CapsuleCollider>();
                var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                int tick = -1, shots = 0, attempts = 0;
                bool impact = false, predicted = false, rayReady = false, cooldownReady = false;
                float proposedSpeed = 0, normalSpeed = 0;
                Vector3 contactNormal = Vector3.zero, targetVelocity = Vector3.right * data.PatrolSpeed;
                Vector3 feet = new Vector3(-.0003958446f, .05f, 40.9637756f), eye = feet + Vector3.up * 1.68f;
                string abilityReason = "not_submitted", queryReason = "not_queried", firstHit = "not_queried", followupReason = "not_observed";
                ulong abilityTick = 0;
                AbilityService service = null;
                EquivalenceInputSequence source = null;
                var history = new System.Collections.Generic.Queue<string>();
                var shotHistory = new System.Collections.Generic.List<string>();
                string Snapshot() => "tick=" + tick + ";time=" + (tick * (double)dt).ToString("F9")
                    + ";shots=" + shots + ";attempts=" + attempts + ";impact=" + impact
                    + ";AbilityResult.Reason=" + abilityReason + ";ability_tick=" + abilityTick
                    + ";query=" + queryReason + ";first_hit=" + firstHit + ";ray_ready=" + rayReady + ";followup_reason=" + followupReason
                    + ";cooldown_ready=" + cooldownReady
                    + ";ready_at=" + (service == null ? "n/a" : service.GetState(AbilityKind.Push).ReadyAt.ToString("F9"))
                    + ";predicted=" + predicted + ";proposed_normal_speed=" + proposedSpeed.ToString("F6")
                    + ";contact_normal=" + contactNormal.ToString("F6") + ";normal_speed=" + normalSpeed.ToString("F6")
                    + ";eye=" + eye.ToString("F6") + ";aim=" + EquivalenceShotGeometry.BoxBounds(collider).center.ToString("F6")
                    + ";box=" + rb.position.ToString("F6") + ";box_rotation=" + rb.rotation.ToString("F6")
                    + ";box_velocity=" + rb.linearVelocity.ToString("F6") + ";box_angular_velocity=" + rb.angularVelocity.ToString("F6")
                    + ";S2=" + targetBody.position.ToString("F6") + ";S2_rotation=" + targetBody.rotation.ToString("F6")
                    + ";S2_velocity=" + targetVelocity.ToString("F6") + ";S2_rb_velocity=" + targetBody.linearVelocity.ToString("F6")
                    + ";S2_angular_velocity=" + targetBody.angularVelocity.ToString("F6")
                    + ";followup_pending=" + source?.C3FollowupPending + ";preparation=" + source?.PreparationShot
                    + ";impact_confirmed=" + source?.Outcome.ImpactConfirmed + ";failure=" + source?.Failure
                    + ";dt=" + dt.ToString("F9") + ";snapshot_age=" + snapshotAge + ";frozen=" + frozen + ";centered=" + centered;
                string Diagnostic(string message) => message + "\n" + Snapshot()
                    + "\nDisparos: " + string.Join("\n", shotHistory)
                    + "\nÚltimos ticks: " + string.Join("\n", history);
                Assert.That(box.center, Is.EqualTo(new Vector3(0, .5f, 44.5f)), Diagnostic("Pose serializada de C3."));
                Assert.That(targetCollider.radius, Is.EqualTo(.45f), Diagnostic("Radio serializado de S2."));
                Assert.That(data.ImpactMinMomentum, Is.EqualTo(40), Diagnostic("Umbral de juego sin cambios."));
                Assert.That(rb.mass, Is.EqualTo(10), Diagnostic("Masa serializada de C3."));
                Assert.That(push.Cooldown, Is.LessThan(.8), Diagnostic("Recarga serializada."));
                var statics = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                    .Where(c => c.enabled && !c.isTrigger && !c.attachedRigidbody && !(c is CharacterController)).ToArray();
                UnityEngine.Physics.SyncTransforms();
                // Z3_Paso_A/C terminan en x=-0,8/+0,8 y z=44,8; B empieza en z=48,75.
                // El frenado observado en z=46,07 no se explica por un sólido estático frontal.
                var preparation = EquivalenceContinuousRoute.CheckC3Preparation(new Vector3(releaseX, .083333969f, 47),
                    Vector3.right * data.PatrolSpeed, box.center, feet, .3f);
                Assert.That(preparation.Reason, Is.EqualTo("preparation_phase"),
                    Diagnostic("Las aperturas antiguas, incluida 3516, no deben iniciar el roce lateral."));
                preparation = EquivalenceContinuousRoute.CheckC3Preparation(new Vector3(-1.85f, .083333969f, 47),
                    Vector3.right * data.PatrolSpeed, box.center, feet, .3f);
                Assert.That(preparation.Reason, Is.EqualTo("ready"), Diagnostic("Debe abrir la preparación centrada."));
                Assert.That(EquivalenceShotGeometry.ClearSweep(box, preparation.End,
                    statics.Select(c => c.bounds), out int blocked), Is.True,
                    Diagnostic(blocked >= 0 ? statics[blocked].name : "Barrido C3"));
                registry.Register(body);
                var world = new GameObject("QA_C3_rayo_normal").AddComponent<RaycastManipulationWorld>();
                var serializedWorld = new SerializedObject(world);
                serializedWorld.FindProperty("_targetLayers").intValue = 1 << collider.gameObject.layer;
                serializedWorld.ApplyModifiedPropertiesWithoutUndo(); world.Initialize(registry);
                service = new AbilityService(new PlayerId(1), world, push);
                source = new EquivalenceInputSequence("T1", continuous: true); source.ResumeAt(22);
                source.ConfigureContinuousPush(push.Cooldown);
                source.ObserveArrival(new SimulationStep(0, dt, 0), true);
                source.ObserveArrival(new SimulationStep(1, dt, dt), true);
                source.ObserveRouteWindow(new SimulationStep(1, dt, dt), false, 21);
                // La regresión antigua fuerza su apertura y restaura sus poses congeladas:
                // el filtro del segundo empuje debe resolver también ese estado real.
                if (!centered) source.ObserveRouteWindow(new SimulationStep(2, dt, 2 * dt), true, 21);
                // Conservar también las tres fixtures originales; el desfase del cliente desplaza
                // solo la autoridad, no la pose observada que abrió su ventana de preparación.
                Vector3 release = new Vector3(releaseX + data.PatrolSpeed * snapshotAge, .083333969f, 47);
                for (int simulationTick = 2; simulationTick * dt <= (centered ? 2.5 : 2); ++simulationTick)
                {
                    tick = simulationTick;
                    float elapsed = (tick - 2) * dt;
                    var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                    if (!centered && ((frozen == 1 && tick == 48) || (frozen == 2 && tick == 60)))
                    {
                        // Fixture original fix9h: continuación física sin su segundo impulso.
                        rb.position = frozen == 1 ? new Vector3(.5685643554f, .8341691494f, 46.120990753f)
                            : new Vector3(.4433987439f, .835793078f, 46.091983795f);
                        rb.rotation = frozen == 1 ? new Quaternion(.4505794048f, -.0582127646f, -.2550715804f, .8535385728f)
                            : new Quaternion(.5267589092f, -.3113588989f, -.0916316807f, .7856108546f);
                        rb.linearVelocity = frozen == 1 ? new Vector3(1.271304965f, .1186185479f, .0471376181f)
                            : new Vector3(.8950520754f, .0996491387f, .6277313828f);
                        Quaternion previous = frozen == 1 ? new Quaternion(.4588684142f, -.0476781055f, -.2349397987f, .855552435f)
                            : new Quaternion(.5194519162f, -.2957571149f, -.0891134739f, .7967159152f);
                        // Velocidad angular estimada de las dos rotaciones consecutivas del CSV.
                        (rb.rotation * Quaternion.Inverse(previous)).ToAngleAxis(out float angle, out var axis);
                        rb.angularVelocity = axis * (angle * Mathf.Deg2Rad / dt);
                        release = new Vector3(frozen == 1 ? -.1892715544f : -.1669922918f, .083333969f, 47)
                            - Vector3.right * (data.PatrolSpeed * elapsed);
                    }
                    Vector3 targetPosition = release + Vector3.right * (data.PatrolSpeed * elapsed);
                    targetBody.position = targetPosition; UnityEngine.Physics.SyncTransforms();
                    box = EquivalenceShotGeometry.BoxBounds(collider);
                    var observedPosition = targetPosition - Vector3.right * (data.PatrolSpeed * snapshotAge);
                    if (centered)
                        source.ObserveRouteWindow(step, EquivalenceContinuousRoute.CheckC3Preparation(observedPosition,
                            Vector3.right * data.PatrolSpeed, box.center, feet, .3f).Reason == "ready", 21);
                    // La caja ya puede estar inclinada/rodando. Consultar el mismo rayo que usará
                    // AbilityService AHORA, sin reutilizar el apuntado del primer vuelo.
                    Vector3 aim = EquivalenceContinuousRoute.AimPoint("C3", box) - eye;
                    var selection = world.Query(new TargetQuery(eye, aim, push.Range, push.Capability));
                    queryReason = selection.Reason.ToString() + ";query_target=" + selection.TargetId;
                    firstHit = UnityEngine.Physics.Raycast(eye, aim.normalized, out var rayHit,
                        Mathf.Infinity, ~0, QueryTriggerInteraction.Ignore)
                        ? rayHit.collider.name + ";distance=" + rayHit.distance.ToString("F6") : "none";
                    rayReady = selection.IsValid && selection.TargetId == body.Id;
                    cooldownReady = step.Time >= service.GetState(AbilityKind.Push).ReadyAt;
                    Vector3 pushed = Vector3.ClampMagnitude(rb.linearVelocity
                        + PushRules.ImpulseDirection(aim) * (push.Impulse / rb.mass), push.MaxSpeed);
                    Vector3 capsuleCenter = targetCollider.transform.TransformPoint(targetCollider.center);
                    float segmentHalf = targetCollider.height * .5f - targetCollider.radius;
                    predicted = EquivalenceShotGeometry.PredictImmediateContact(box.center, collider.transform.rotation,
                        collider.size * .5f, pushed, rb.angularVelocity,
                        capsuleCenter - Vector3.up * segmentHalf, capsuleCenter + Vector3.up * segmentHalf,
                        targetCollider.radius, targetVelocity, 0, dt, out _, out _, out proposedSpeed);
                    followupReason = !rayReady ? "raycast:" + selection.Reason : !cooldownReady ? "cooldown"
                        : !predicted ? "contact" : !SentinelImpactRules.IsNeutralizingImpact(rb.mass, proposedSpeed, data) ? "momentum" : "ready";
                    source.ObserveC3Followup(step, followupReason == "ready");
                    var frame = source.Sample(step);
                    if (frozen == 1 && tick == 49)
                        Assert.That(frame.AbilityPressed, Is.False,
                            Diagnostic("Rechazar el primer tick legal que falló en la build Offline."));
                    if (frame.AbilityPressed)
                    {
                        ++attempts;
                        var request = new AbilityRequest(new CommandId(new PlayerId(1), (ulong)attempts, 1), AbilityKind.Push, aim.normalized);
                        var result = service.Simulate(request, eye, aim.normalized, step);
                        abilityReason = result.Reason.ToString(); abilityTick = result.Tick;
                        if (result.Accepted) ++shots;
                        shotHistory.Add(Snapshot());
                        Assert.That(result.Accepted, Is.True,
                            Diagnostic("Cada empuje emitido debe atravesar el raycast y cooldown normales."));
                        source.Outcome.Begin("C3", step.Time, box.center, feet, transportGrace: snapshotAge > 0 ? .25 : 0,
                            submittedTick: step.Tick, preparation: source.PreparationShot);
                        source.Outcome.AcceptPush(result.Tick, step.Time, box.center);
                    }
                    // Probar la normal de la pareja caja/cápsula al entrar en contacto. PhysX sí
                    // resuelve suelo/S2; no se inventa una neutralización por solapar centros.
                    contactNormal = Vector3.zero; normalSpeed = 0;
                    Vector3 nextPosition = rb.position + rb.linearVelocity * dt;
                    Quaternion nextRotation = Quaternion.AngleAxis(rb.angularVelocity.magnitude * dt * Mathf.Rad2Deg,
                        rb.angularVelocity.normalized) * rb.rotation;
                    if (UnityEngine.Physics.ComputePenetration(collider, nextPosition, nextRotation,
                        targetCollider, targetPosition + Vector3.right * (data.PatrolSpeed * dt), targetBody.rotation,
                        out var separation, out _))
                    {
                        contactNormal = -separation;
                        normalSpeed = SentinelImpactRules.ImpactorNormalSpeed(rb.linearVelocity - targetVelocity, contactNormal,
                            targetPosition - rb.position, targetVelocity);
                        impact = SentinelImpactRules.IsNeutralizingImpact(rb.mass, normalSpeed, data);
                    }
                    history.Enqueue("before_physics;" + Snapshot());
                    UnityEngine.Physics.Simulate(dt);
                    if (impact) source.Outcome.ConfirmImpact("S2", "Impact", "C3", step.Tick);
                    history.Enqueue("after_physics;" + Snapshot());
                    while (history.Count > 16) history.Dequeue();
                    Assert.That(source.Outcome.Observe(step.Time, false, impact,
                        EquivalenceShotGeometry.BoxBounds(collider).center), Is.Null,
                        Diagnostic("El observador no debe abortar antes de un Impact válido."));
                    if (impact) break;
                }
                Assert.That(shots, Is.InRange(1, 2), Diagnostic("C3 admite éxito con el primer o segundo empuje."));
                Assert.That(source.Failure, Is.Null, Diagnostic("La ruta no debe fallar."));
                Assert.That(impact, Is.True, Diagnostic("Exigir contacto real caja/S2 con normal y momento neutralizantes."));
                Assert.That(source.Outcome.ImpactConfirmed, Is.True, Diagnostic("Exigir causa Impact de C3 sobre S2."));
                Assert.That(source.Outcome.Active, Is.False, Diagnostic("El Impact debe cerrar el observador."));
                // Esto valida un replay físico, no eventos de MonoBehaviour ni victoria de la build.
            }
            finally
            {
                registry.Dispose(); UnityEngine.Physics.simulationMode = previousMode;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ProxyObservationStillRejectsWallsOtherBoxesAndOutOfRange()
        {
            var target = new GameObject("proxy_caja");
            var blocker = new GameObject("oclusor");
            try
            {
                target.transform.position = new Vector3(0, 1, 4);
                target.transform.localScale = new Vector3(2, 1, 2);
                var box = target.AddComponent<BoxCollider>();
                var rb = target.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.detectCollisions = false;
                Vector3 eye = Vector3.up;
                var wall = blocker.AddComponent<BoxCollider>();
                blocker.transform.position = new Vector3(0, 1, 2);
                UnityEngine.Physics.SyncTransforms();
                Assert.That(EquivalenceShotGeometry.Visible(eye, 10, box, new[] { box }), Is.False);
                var other = blocker.AddComponent<Rigidbody>(); other.isKinematic = true; other.detectCollisions = false;
                UnityEngine.Physics.SyncTransforms();
                Assert.That(EquivalenceShotGeometry.Visible(eye, 10, box, new[] { box, wall }), Is.False);
                blocker.SetActive(false);
                Assert.That(EquivalenceShotGeometry.Visible(eye, 2, box, new[] { box }), Is.False);
                Assert.That(EquivalenceShotGeometry.Visible(eye, 3.1f, box, new[] { box }), Is.True,
                    "La distancia de entrada al OBB debe conservar metros del mundo bajo escala.");
            }
            finally { Object.DestroyImmediate(target); Object.DestroyImmediate(blocker); }
        }
    }
}
