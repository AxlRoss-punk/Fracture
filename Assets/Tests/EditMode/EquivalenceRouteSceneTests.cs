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
        [TestCase(1.65f, 0f), TestCase(1.68f, 0f), TestCase(1.65f, 1.2f), TestCase(1.68f, 1.2f)]
        public void D053BIsOccludedOrOutOfRangeFromNorthOfTheUnmovedCrate(float eyeHeight, float jump)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var pickup = Object.FindObjectsByType<DevicePiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(p => p.PieceId == EquivalenceDevicePrologue.SecondPiece);
                var driver = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b && b.GetType().FullName == "Fracture.Offline.OfflineSimulationDriver");
                using var serialized = new SerializedObject(driver);
                var query = (RaycastInteractionWorld)serialized.FindProperty("_interactionWorld").objectReferenceValue;
                var data = (InteractionData)serialized.FindProperty("_interactionData").objectReferenceValue;
                for (Transform parent = query.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                var box = pickup.transform.Find("Visual").GetComponent<BoxCollider>();
                foreach (float z in new[] { 10.2f, 11f })
                foreach (float aimHeight in new[] { .8f, 1.55f })
                {
                    Vector3 eye = new Vector3(-5.8f, eyeHeight + jump, z);
                    Vector3 aim = box.transform.TransformPoint(new Vector3(0, aimHeight, 0));
                    var result = query.Query(new InteractionQuery(eye, aim - eye, data.Range));
                    Assert.That(result.IsValid && ReferenceEquals(result.Target, pickup), Is.False,
                        "B no debe concederse apuntando por encima de Caja_05 sin despejarla.");
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase(1.65f), TestCase(1.68f)]
        public void D053ElevatedACannotBeCollectedFromTheGroundWestOfItsPlatform(float eyeHeight)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var pickup = Object.FindObjectsByType<DevicePiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(p => p.PieceId == EquivalenceDevicePrologue.FirstPiece);
                var driver = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b && b.GetType().FullName == "Fracture.Offline.OfflineSimulationDriver");
                using var serialized = new SerializedObject(driver);
                var query = (RaycastInteractionWorld)serialized.FindProperty("_interactionWorld").objectReferenceValue;
                var data = (InteractionData)serialized.FindProperty("_interactionData").objectReferenceValue;
                for (Transform parent = query.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                var box = pickup.transform.Find("Visual").GetComponent<BoxCollider>();
                Vector3 eye = new Vector3(7.9f, eyeHeight, 15.3f);
                Vector3 aim = box.transform.TransformPoint(box.center);
                var result = query.Query(new InteractionQuery(eye, aim - eye, data.Range));
                Assert.That(result.IsValid && ReferenceEquals(result.Target, pickup), Is.False,
                    "A debe exigir subir. El alcance hasta el primer impacto permite E desde el suelo al oeste.");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase(-2f, .35f, 1.8f, 1.65f), TestCase(-2f, .5f, 2f, 1.68f), TestCase(2f, .5f, 2f, 1.68f)]
        public void ArtificialDevicePreparationHasStaticSupportClearCapsulesAndNormalInteraction(
            float spawnX, float radius, float height, float eyeHeight)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var config = DeviceAssemblySceneConfig.FindFor(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
                Assert.That(config && config.BlockingEnabled, Is.True, "El prólogo se acredita con bloqueo activo.");
                var pickups = Object.FindObjectsByType<DevicePiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                // Leer los puertos serializados sin añadir dependencia del assembly Offline.
                var driver = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b && b.GetType().FullName == "Fracture.Offline.OfflineSimulationDriver");
                var serializedDriver = new SerializedObject(driver);
                var query = (RaycastInteractionWorld)serializedDriver.FindProperty("_interactionWorld").objectReferenceValue;
                Assert.That(query && query.IsConfigured, Is.True);
                for (Transform parent = query.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var interactionData = (InteractionData)serializedDriver.FindProperty("_interactionData").objectReferenceValue;
                Assert.That(interactionData && interactionData.IsValid, Is.True);
                foreach (ulong id in new[] { EquivalenceDevicePrologue.FirstPiece, EquivalenceDevicePrologue.SecondPiece })
                {
                    var pickup = pickups.Single(p => p.PieceId == id);
                    var collider = pickup.transform.Find("Visual").GetComponent<BoxCollider>();
                    Assert.That(collider && collider.enabled && collider.gameObject.activeInHierarchy, Is.True);
                    UnityEngine.Physics.SyncTransforms();
                    Vector3 aim = collider.transform.TransformPoint(collider.center);
                    Assert.That(aim.y, Is.GreaterThan(pickup.transform.position.y + .5f), "No apuntar al suelo/pivote.");
                    Vector3 destination = EquivalenceDevicePrologue.PreparationFeet(id, pickup.transform.position);
                    float sweepRadius = radius + .08f;
                    Vector3 bottom = destination + Vector3.up * (sweepRadius + .08f);
                    Vector3 top = destination + Vector3.up * (height - sweepRadius + .08f);
                    // Solo verifica la pose de colocación: no certifica los caminos A/B de D-053.
                    foreach (var solid in UnityEngine.Physics.OverlapCapsule(bottom, top, sweepRadius,
                        ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (solid is CharacterController) continue;
                        Assert.Fail(id + ": preparación=" + destination + ";bloqueo=" + solid.name);
                    }
                    Assert.That(UnityEngine.Physics.Raycast(destination + Vector3.up * .1f, Vector3.down,
                        out var support, .2f, ~0, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(support.collider.attachedRigidbody, Is.Null, "Pies sobre geometría estática.");
                    Vector3 eye = destination + Vector3.up * eyeHeight;
                    var result = query.Query(new InteractionQuery(eye, aim - eye, interactionData.Range));
                    Assert.That(result.IsValid, Is.True, id + ": " + result.Reason);
                    Assert.That(result.Target, Is.SameAs(pickup));
                }
                // Tras confirmar se vuelve artificialmente al refugio; el reloj del caso empieza allí.
                Vector3 start = EquivalenceDevicePrologue.PreparationExit(spawnX > 0);
                Vector3 firstStage = EquivalenceContinuousRoute.Waypoints("C1")[0];
                Vector3 toFirstStage = firstStage - start;
                float routeRadius = radius + .08f;
                foreach (var hit in UnityEngine.Physics.CapsuleCastAll(
                    start + Vector3.up * (routeRadius + .08f),
                    start + Vector3.up * (height - routeRadius + .08f), routeRadius,
                    toFirstStage.normalized, toFirstStage.magnitude, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider is CharacterController) continue;
                    Assert.Fail("prólogo -> C1;bloqueo=" + hit.collider.name);
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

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
                    .Single(s => s.Id.Value == 1000);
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

        [TestCase(.02f, 0f, 0f, 41f, 0f)]
        [TestCase(1f / 64, 0f, 0f, 41f, 0f)]
        [TestCase(1f / 64, .103f, 0f, 41f, 0f)]
        [TestCase(1f / 64, 0f, -.0004513205f, 40.9637146f, 60f)]
        [TestCase(.02f, 0f, -.04f, 40.96f, 60f)]
        [TestCase(.02f, 0f, .04f, 41.04f, 60f)]
        [TestCase(1f / 64, 0f, -.04f, 40.96f, 60f)]
        [TestCase(1f / 64, 0f, .04f, 41.04f, 60f)]
        [TestCase(1f / 64, .103f, -.04f, 40.96f, 60f)]
        [TestCase(1f / 64, .103f, .04f, 41.04f, 60f)]
        [TestCase(.02f, 0f, -.079f, 41f, 60f)]
        [TestCase(.02f, 0f, .079f, 41f, 60f)]
        [TestCase(1f / 64, .103f, -.079f, 41f, 60f)]
        [TestCase(1f / 64, .103f, .079f, 41f, 60f)]
        public void C3OneNormalPushClearsSerializedDoorwayWithPhysX(float dt, float snapshotAge,
            float arrivalX, float arrivalZ, float settleSeconds)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            var previousMode = UnityEngine.Physics.simulationMode;
            var registry = new ManipulationRegistry();
            try
            {
                UnityEngine.Physics.simulationMode = SimulationMode.Script;
                var body = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == "Caja_01");
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var rb = body.GetComponent<Rigidbody>();
                var collider = body.GetComponentInChildren<BoxCollider>();
                var initial = EquivalenceShotGeometry.BoxBounds(collider);
                Assert.That(initial.center, Is.EqualTo(new Vector3(0, .5f, 44.5f)), "Caja natural, sin recolocar.");
                Assert.That(EquivalenceContinuousRoute.C3Cleared(initial), Is.False);
                var doorway = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                    .Single(c => c.name == "Z3_Paso_B");
                Assert.That(doorway.bounds.max.z, Is.EqualTo(44.8f).Within(.001f));
                var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                registry.Register(body);
                var world = new GameObject("QA_C3_empuje_unico").AddComponent<RaycastManipulationWorld>();
                var serializedWorld = new SerializedObject(world);
                serializedWorld.FindProperty("_targetLayers").intValue = 1 << collider.gameObject.layer;
                serializedWorld.ApplyModifiedPropertiesWithoutUndo(); world.Initialize(registry);
                var service = new AbilityService(new PlayerId(1), world, push);
                var source = new EquivalenceInputSequence("T1", continuous: true);
                source.ResumeAt(22);
                // La prueba anterior partía exactamente del waypoint y de una caja recién
                // cargada. El fallo real llega con deriva tras un minuto de simulación.
                UnityEngine.Physics.SyncTransforms();
                for (int tick = 0; tick * dt < settleSeconds; ++tick) UnityEngine.Physics.Simulate(dt);
                Vector3 feet = new Vector3(arrivalX, 0, arrivalZ);
                Vector3 eye = feet + Vector3.up * (snapshotAge > 0 ? 1.68f : 1.65f);
                var snapshots = new System.Collections.Generic.List<Bounds>();
                var rotations = new System.Collections.Generic.List<Quaternion>();
                var settledSnapshots = new System.Collections.Generic.List<bool>();
                int submitted = -1, accepted = -1, shots = 0;
                bool acceptanceRelayed = false;
                string failure = null;
                UnityEngine.Physics.SyncTransforms();
                for (int tick = 0; tick * dt <= 3; ++tick)
                {
                    var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                    var box = EquivalenceShotGeometry.BoxBounds(collider);
                    snapshots.Add(box);
                    rotations.Add(collider.transform.rotation);
                    settledSnapshots.Add(rb.linearVelocity.sqrMagnitude <= .01f && rb.angularVelocity.sqrMagnitude <= .01f);
                    int observedTick = Mathf.Max(0, tick - Mathf.CeilToInt(snapshotAge / dt));
                    var observed = snapshots[observedTick];
                    // Sample actualiza Index con el reloj del guion; mirar el tramo después de muestrear.
                    bool pressed = source.Sample(step).AbilityPressed;
                    if (source.Legs[source.Index].Name == "C3" && pressed)
                    {
                        ++shots; submitted = tick;
                        source.Outcome.Begin("C3", step.Time, observed.center, feet,
                            transportGrace: snapshotAge > 0 ? .25 : 0, submittedTick: step.Tick);
                    }
                    // El cliente solo solicita. Una única autoridad consume el input retrasado
                    // y ejecuta el raycast/Push de producción; no se aplica otro impulso al proxy.
                    if (submitted >= 0 && accepted < 0 && (tick - submitted) * dt + 1e-7 >= snapshotAge)
                    {
                        Vector3 aim = EquivalenceContinuousRoute.AimPoint("C3", observed, eye) - eye;
                        var request = new AbilityRequest(new CommandId(new PlayerId(1), (ulong)tick, 1), AbilityKind.Push, aim.normalized);
                        var result = service.Simulate(request, eye, aim.normalized, step);
                        Assert.That(result.Accepted, Is.True, "AbilityResult=" + result.Reason + ";tick=" + tick);
                        Assert.That(rb.linearVelocity.magnitude, Is.EqualTo(Mathf.Min(push.Impulse / rb.mass, push.MaxSpeed)).Within(.001f));
                        Assert.That(rb.linearVelocity.z, Is.EqualTo(rb.linearVelocity.magnitude).Within(.001f));
                        Assert.That(rb.linearVelocity.x, Is.EqualTo(0).Within(.00001f));
                        accepted = tick;
                    }
                    if (accepted >= 0 && !acceptanceRelayed && (tick - accepted) * dt + 1e-7 >= snapshotAge)
                    {
                        source.Outcome.AcceptPush((ulong)accepted, step.Time, observed.center);
                        acceptanceRelayed = true;
                    }
                    failure = source.Outcome.Observe(step.Time, false, false, observed.center,
                        EquivalenceContinuousRoute.C3Cleared(observed),
                        source.Outcome.ObserveClearancePose(step.Time, observed.center, rotations[observedTick])
                            && settledSnapshots[observedTick]);
                    Assert.That(failure, Is.Null, "tick=" + tick + ";box=" + box + ";velocity=" + rb.linearVelocity);
                    UnityEngine.Physics.Simulate(dt);
                }
                var finalBox = EquivalenceShotGeometry.BoxBounds(collider);
                Assert.That(shots, Is.EqualTo(1));
                Assert.That(source.Outcome.ClearanceConfirmed, Is.True, "box=" + finalBox + ";velocity=" + rb.linearVelocity);
                Assert.That(source.Outcome.ImpactConfirmed, Is.False, "S2 no es objetivo de este tiro.");
                Assert.That(finalBox.min.z, Is.GreaterThan(doorway.bounds.max.z + .05f),
                    "Todo el volumen debe salir del paso con margen, sin depender de milímetros.");
                Assert.That(EquivalenceContinuousRoute.C3Cleared(finalBox), Is.True, "El despeje debe persistir al asentarse.");
                // El recorrido elegido esquiva la caja asentada, con ambas cápsulas.
                foreach (float radius in new[] { .35f, .5f })
                {
                    Vector3 start = feet;
                    float height = radius == .5f ? 2 : 1.8f;
                    foreach (string stage in new[] { "rodeo_Z3", "B" })
                    foreach (var end in EquivalenceContinuousRoute.Waypoints(stage))
                    {
                        Vector3 delta = end - start;
                        foreach (var hit in UnityEngine.Physics.CapsuleCastAll(start + Vector3.up * (radius + .08f),
                            start + Vector3.up * (height - radius + .08f), radius,
                            delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit.collider is CharacterController || hit.collider.GetComponentInParent<SentinelController>()) continue;
                            Assert.Fail(stage + ": " + start + " -> " + end + ";bloqueo=" + hit.collider.name);
                        }
                        start = end;
                    }
                }
                // No prueba percepción/neutralización: PhysX EditMode no ejecuta esos callbacks.
                // El cruce con IA y la victoria requieren una corrida continua en build.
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
