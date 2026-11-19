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
                var feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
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
                // Primera muestra de liberación esperada (~27,03..27,09), no esperar
                // artificialmente hasta que S1 ya esté al lado de la caja.
                Vector3 position = new Vector3(0, .083f, 27.05f);
                Vector3 velocity = Vector3.back * s1.Data.ChaseSpeed;
                Assert.That(EquivalenceContinuousRoute.TryIntercept(position, velocity, SentinelState.Chase,
                    box.center, feet, speed, corridor, .3f, EquivalenceContinuousRoute.ImpactFlightLimit, out var end, aim,
                    EquivalenceContinuousRoute.ImpactContactMargin), Is.True);
                Assert.That(EquivalenceShotGeometry.ClearSweep(box, end, statics.Select(c => c.bounds)), Is.True,
                    "El volumen completo de la caja hasta la intercepción no puede cruzar sólidos estáticos.");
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
                    Assert.That(EquivalenceShotGeometry.Visible(eye, 10, collider, boxes, aim), Is.True);
                    Assert.That(aim, Is.EqualTo(box.center), "Puntería normal al centro, sin desplazar el punto de impacto.");
                    Vector3 launch = PushRules.ImpulseDirection(aim - eye);
                    Assert.That(launch.y, Is.Zero);
                    Assert.That(launch, Is.EqualTo(Vector3.forward), "El empuje normal debe seguir el carril al norte.");
                    Assert.That(corridor - Mathf.Abs(box.center.x - position.x), Is.EqualTo(.70f).Within(.001f));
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

        [TestCase(.02f), TestCase(1f / 64)]
        public void SerializedCrateNormalPushReachesObservedChaseBeforeLosingImpactMomentum(float dt)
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
                Vector3 feet = EquivalenceContinuousRoute.Waypoints("C2_impacto").Last();
                Vector3 eye = feet + Vector3.up * 1.68f;
                registry.Register(body);
                var world = new GameObject("QA_rayo_normal").AddComponent<RaycastManipulationWorld>();
                var serializedWorld = new SerializedObject(world);
                serializedWorld.FindProperty("_targetLayers").intValue = 1 << collider.gameObject.layer;
                serializedWorld.ApplyModifiedPropertiesWithoutUndo();
                world.Initialize(registry);
                UnityEngine.Physics.SyncTransforms();
                var service = new AbilityService(new PlayerId(1), world, push);
                Vector3 aim = box.center - eye;
                var request = new AbilityRequest(new CommandId(new PlayerId(1), 1, 1), AbilityKind.Push, aim.normalized);
                Assert.That(service.Simulate(request, eye, aim.normalized, new SimulationStep(1, dt, 0)).Accepted, Is.True);
                Assert.That(rb.linearVelocity.magnitude, Is.EqualTo(Mathf.Min(push.Impulse / rb.mass, push.MaxSpeed)).Within(.001f));
                Assert.That(Vector3.Distance(rb.linearVelocity.normalized, PushRules.ImpulseDirection(aim)), Is.LessThan(.001f));
                Assert.That(rb.linearVelocity.normalized, Is.EqualTo(Vector3.forward));
                // S1 observado en x=0; solo se calcula su posición, no se modifica su IA/collider.
                // La caja sí conserva suelo, fricción, masa y colliders serializados en PhysX.
                float shotDelay = (float)(System.Math.Ceiling((.3 - 1e-7) / dt) * dt);
                Vector3 sentinel = new Vector3(0, .083f, 27.05f) + Vector3.back * (data.ChaseSpeed * shotDelay);
                bool contact = false;
                for (float time = dt; time <= EquivalenceContinuousRoute.ImpactFlightLimit; time += dt)
                {
                    UnityEngine.Physics.Simulate(dt);
                    Vector3 separation = sentinel + Vector3.back * (data.ChaseSpeed * time)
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
