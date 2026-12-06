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
        [Test, Category("Escena")]
        public void C12FirstBoxPoseOverlapsOfflineS3ButNotHostS3()
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            try
            {
                var box = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == "Caja_02").GetComponentInChildren<BoxCollider>(true);
                var sentinel = Object.FindObjectsByType<SentinelController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(s => s.Id.Value == 1002 || s.name == "Centinela_Z1").GetComponent<CapsuleCollider>();
                // Los cuerpos y actores empiezan inactivos hasta que la composición los activa;
                // ComputePenetration ignora colliders desactivados.
                foreach (Component c in new Component[] { box, sentinel })
                    for (Transform p = c.transform; p; p = p.parent) p.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                // CSV c12 T1_tp Offline, t=2,65999895 s: el vuelco ya recibe despenetración lateral.
                var position = new Vector3(-.0009107962f, .6922021508f, 14.04735565f);
                var rotation = new Quaternion(.5898897648f, -.0407035649f, .0376550481f, .8055776954f);
                bool overlap = UnityEngine.Physics.ComputePenetration(box, position, rotation,
                    sentinel, new Vector3(-.8605489731f, .0833339691f, 13.6f), Quaternion.identity,
                    out _, out float distance);
                Assert.That(overlap, Is.True, "La discrepancia de c12 contiene una colisión física, no solo otro reloj CSV.");
                Assert.That(distance, Is.GreaterThan(.001f));
                Assert.That(UnityEngine.Physics.ComputePenetration(box, position, rotation,
                    sentinel, new Vector3(-4.95f, .0833339691f, 15), Quaternion.identity, out _, out _), Is.False);
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase(.02f, -2.8f), TestCase(.02f, -2.5f), TestCase(1f / 64, -2.8f), TestCase(1f / 64, -2.5f), Category("Escena")]
        public void SynchronizedFirstPushSettlesLikeTheSamePushWithoutIncidentalS3Contact(float dt, float phaseX)
        {
            var previousMode = UnityEngine.Physics.simulationMode;
            var final = new Vector3[2];
            try
            {
                UnityEngine.Physics.simulationMode = SimulationMode.Script;
                for (int trial = 0; trial < 2; ++trial)
                {
                    EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
                    var first = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Single(b => b.name == "Caja_02");
                    for (Transform p = first.transform; p; p = p.parent) p.gameObject.SetActive(true);
                    foreach (var other in Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                        if (other != first)
                            foreach (var collider in other.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                    var sentinel = Object.FindObjectsByType<SentinelController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Single(s => s.name == "Centinela_Z1");
                    for (Transform p = sentinel.transform; p; p = p.parent) p.gameObject.SetActive(true);
                    sentinel.GetComponent<CapsuleCollider>().enabled = trial == 1;
                    var barrier = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                        .Single(g => g && g.name == "Barrera_SalaB"
                            && g.GetType().FullName == "Fracture.Networking.FusionAdapter.SentinelGate")
                        .GetComponentInChildren<BoxCollider>();
                    Assert.That(barrier.enabled && barrier.gameObject.activeInHierarchy, Is.True,
                        "El empuje conserva la barrera de SalaB cerrada.");
                    var body = first.GetComponent<Rigidbody>();
                    var registry = new ManipulationRegistry();
                    try
                    {
                        registry.Register(first);
                        var world = new GameObject("QA_C1_g4").AddComponent<RaycastManipulationWorld>();
                        using (var serialized = new SerializedObject(world))
                        {
                            serialized.FindProperty("_targetLayers").intValue = 1 << first.gameObject.layer;
                            serialized.ApplyModifiedPropertiesWithoutUndo();
                        }
                        world.Initialize(registry);
                        var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                        var service = new AbilityService(new PlayerId(1), world, push);
                        bool fired = false;
                        Vector3 stable = Vector3.zero;
                        for (int tick = 0; tick * dt <= 4.6f; ++tick)
                        {
                            float elapsed = tick * dt;
                            float eastSeconds = (5 - phaseX) / sentinel.Data.PatrolSpeed;
                            float northSeconds = Mathf.Max(0, elapsed - eastSeconds - sentinel.Data.PatrolWaitTime);
                            sentinel.transform.position = new Vector3(Mathf.Min(5, phaseX + elapsed * sentinel.Data.PatrolSpeed),
                                .083334f, Mathf.Min(15, 13.6f + northSeconds * sentinel.Data.PatrolSpeed));
                            UnityEngine.Physics.SyncTransforms();
                            if (!fired && elapsed >= 2.2f)
                            {
                                var eye = EquivalenceSequence.FirstBoxFeet + Vector3.up * 1.65f;
                                var ray = EquivalenceContinuousRoute.AimPoint("C1", first.GetComponentInChildren<Collider>().bounds) - eye;
                                var request = new AbilityRequest(new CommandId(new PlayerId(1), 1, 1), AbilityKind.Push, ray.normalized);
                                Assert.That(service.Simulate(request, eye, ray.normalized, new SimulationStep((ulong)tick, dt, elapsed)).Accepted, Is.True);
                                fired = true;
                            }
                            UnityEngine.Physics.Simulate(dt);
                            if (elapsed < 4.3f) stable = body.position;
                            else Assert.That(Vector3.Distance(stable, body.position), Is.LessThanOrEqualTo(.02f), "Exigir apoyo, sin recolocar la caja.");
                        }
                        Assert.That(fired, Is.True);
                        final[trial] = body.position;
                    }
                    finally { registry.Dispose(); }
                }
                Assert.That(Mathf.Abs(final[0].x - final[1].x), Is.LessThanOrEqualTo(.1f));
                Assert.That(Mathf.Abs(final[0].y - final[1].y), Is.LessThanOrEqualTo(.05f));
                Assert.That(Mathf.Abs(final[0].z - final[1].z), Is.LessThanOrEqualTo(.1f));
            }
            finally
            {
                UnityEngine.Physics.simulationMode = previousMode;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void D053N2CoreThroatFitsEveryHorizontalCrateRotationAndPreventsWalkingBesideTheUnmovedCrate()
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N2_CampoMagnetico.unity", OpenSceneMode.Single);
            try
            {
                var colliders = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                var south = colliders.Single(c => c.name == "SalaNucleo_Este_Sur");
                var north = colliders.Single(c => c.name == "SalaNucleo_Este_Norte");
                var crate = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == "Caja_07");
                for (Transform parent = crate.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                UnityEngine.Physics.SyncTransforms();
                var box = crate.GetComponentInChildren<BoxCollider>();
                float width = box.size.x * Mathf.Abs(box.transform.lossyScale.x);
                float depth = box.size.z * Mathf.Abs(box.transform.lossyScale.z);
                float throat = north.bounds.min.z - south.bounds.max.z;
                Assert.That(throat, Is.EqualTo(2.14f).Within(.002f));
                Assert.That(throat, Is.GreaterThan(Mathf.Sqrt(width * width + depth * depth) + .01f),
                    "La proyección horizontal máxima del cubo ocurre a 45 grados.");
                float largestSideGap = Mathf.Max(box.bounds.min.z - south.bounds.max.z, north.bounds.min.z - box.bounds.max.z);
                Assert.That(largestSideGap, Is.LessThan(.70f), "La cápsula Offline r=0,35 no pasa junto al tapón inicial.");
                var lip = colliders.Single(c => c.name == "SalaNucleo_Reborde");
                Assert.That(lip.bounds.max.y, Is.EqualTo(.5f).Within(.002f));
                Assert.That(lip.bounds.min.z, Is.EqualTo(south.bounds.max.z).Within(.002f));
                Assert.That(lip.bounds.max.z, Is.EqualTo(north.bounds.min.z).Within(.002f));
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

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

        [TestCase(1.65f, 0f), TestCase(1.68f, 0f), TestCase(1.65f, 1.2f), TestCase(1.68f, 1.2f)]
        public void D053ElevatedACannotBeCollectedFromTheGroundWestOfItsPlatform(float eyeHeight, float jump)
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
                Vector3 eye = new Vector3(7.9f, eyeHeight + jump, 15.3f);
                Vector3 aim = box.transform.TransformPoint(box.center);
                var result = query.Query(new InteractionQuery(eye, aim - eye, data.Range));
                Assert.That(result.IsValid && ReferenceEquals(result.Target, pickup), Is.False,
                    "A debe exigir subir. El alcance hasta el primer impacto permite E desde el suelo al oeste.");
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        // Poses exteriores accesibles por suelo; las cajas permanecen en su pose serializada.
        [TestCase("N2_CampoMagnetico", 2001UL, 1.65f, 0f)]
        [TestCase("N2_CampoMagnetico", 2001UL, 1.68f, 0f)]
        [TestCase("N2_CampoMagnetico", 2001UL, 1.65f, 1.2f)]
        [TestCase("N2_CampoMagnetico", 2001UL, 1.68f, 1.2f)]
        [TestCase("N3_AccesoNucleo", 3001UL, 1.65f, 0f)]
        [TestCase("N3_AccesoNucleo", 3001UL, 1.68f, 0f)]
        [TestCase("N3_AccesoNucleo", 3001UL, 1.65f, 1.2f)]
        [TestCase("N3_AccesoNucleo", 3001UL, 1.68f, 1.2f)]
        public void D053CoreCannotBeCollectedFromOutsideWithItsBlockUnmoved(
            string level, ulong piece, float eyeHeight, float jump)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/" + level + ".unity", OpenSceneMode.Single);
            try
            {
                var pickup = Object.FindObjectsByType<DevicePiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(p => p.PieceId == piece);
                var query = InteractionPort(out var data);
                UnityEngine.Physics.SyncTransforms();
                var box = pickup.transform.Find("Visual").GetComponent<BoxCollider>();
                Vector3[] feet = level == "N2_CampoMagnetico"
                    ? new[] { new Vector3(-4.7f, 0, 14), new Vector3(-5, 0, 12), new Vector3(-5, 0, 16),
                        new Vector3(-10.5f, 0, 10.2f), new Vector3(-10.5f, 0, 18.35f), new Vector3(-6.4f, 0, 16.3f) }
                    : new[] { new Vector3(-10.5f, 0, 18.95f), new Vector3(-6.6f, 0, 16.3f),
                        new Vector3(-10.5f, 0, 13), new Vector3(-6.6f, 0, 13) };
                // Cápsula offline r=0,35: queda a 2 cm del borde sur (z=13,6), sin tocarlo.
                // La esquina del collider girado alcanza más al sur que su centro.
                if (level == "N3_AccesoNucleo" && eyeHeight < 1.66f)
                    feet = feet.Concat(new[] { new Vector3(-10.542f, 0, 13.23f) }).ToArray();
                foreach (Vector3 start in feet)
                {
                    Assert.That(UnityEngine.Physics.Raycast(start + Vector3.up * .1f, Vector3.down,
                        out var support, .2f, ~0, QueryTriggerInteraction.Ignore), Is.True, "Apoyo: " + start);
                    Assert.That(support.collider.attachedRigidbody, Is.Null);
                    foreach (float x in new[] { -.34f, 0f, .34f })
                    foreach (float y in new[] { .1f, .8f, 1.05f, 1.08f, 1.5f })
                    foreach (float z in new[] { -.34f, 0f, .34f })
                    {
                        Vector3 eye = start + Vector3.up * (eyeHeight + jump);
                        Vector3 aim = box.transform.TransformPoint(new Vector3(x, y, z));
                        var result = query.Query(new InteractionQuery(eye, aim - eye, data.Range));
                        Assert.That(result.IsValid && ReferenceEquals(result.Target, pickup), Is.False,
                            "No debe concederse el núcleo sin mover el tapón: pies=" + start + ";salto=" + jump
                            + ";apuntado=" + aim + ";distancia=" + result.Distance);
                    }
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase("N1_Experimento", 1002UL, -8.5f, .9f, 8.8f)]
        [TestCase("N2_CampoMagnetico", 2001UL, -9f, 0f, 16.3f)]
        [TestCase("N3_AccesoNucleo", 3001UL, -9f, 1.8f, 16.3f)]
        public void D053PieceIsInteractableFromItsStaticAccess(string level, ulong piece, float x, float y, float z)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/" + level + ".unity", OpenSceneMode.Single);
            try
            {
                var pickup = Object.FindObjectsByType<DevicePiecePickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(p => p.PieceId == piece);
                var query = InteractionPort(out var data);
                UnityEngine.Physics.SyncTransforms();
                Vector3 feet = new Vector3(x, y, z);
                Assert.That(UnityEngine.Physics.Raycast(feet + Vector3.up * .1f, Vector3.down,
                    out var support, .2f, ~0, QueryTriggerInteraction.Ignore), Is.True);
                Assert.That(support.collider.attachedRigidbody, Is.Null);
                var box = pickup.transform.Find("Visual").GetComponent<BoxCollider>();
                foreach (float eyeHeight in new[] { 1.65f, 1.68f })
                {
                    Vector3 eye = feet + Vector3.up * eyeHeight;
                    var result = query.Query(new InteractionQuery(eye, box.transform.TransformPoint(box.center) - eye, data.Range));
                    Assert.That(result.IsValid && ReferenceEquals(result.Target, pickup), Is.True, result.Reason.ToString());
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        private static RaycastInteractionWorld InteractionPort(out InteractionData data)
        {
            var driver = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(b => b && b.GetType().FullName == "Fracture.Offline.OfflineSimulationDriver");
            using var serialized = new SerializedObject(driver);
            var query = (RaycastInteractionWorld)serialized.FindProperty("_interactionWorld").objectReferenceValue;
            data = (InteractionData)serialized.FindProperty("_interactionData").objectReferenceValue;
            for (Transform parent = query.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
            return query;
        }

        [TestCase("N2_CampoMagnetico"), TestCase("N3_AccesoNucleo")]
        public void D053LoadBanksKeepSupportClearCapsulesShotAndDistanceFromTheNewPatrol(string level)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/" + level + ".unity", OpenSceneMode.Single);
            try
            {
                var type = System.Type.GetType("Fracture.QA.N1bSceneBank, Assembly-CSharp", true);
                object bank = type.GetMethod("ForScene").Invoke(null, new object[] { level });
                string template = (string)type.GetField("TemplateName").GetValue(bank);
                var body = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == template);
                for (Transform parent = body.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                var sentinel = Object.FindObjectsByType<SentinelController>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(s => s.name == "Centinela_Z1");
                var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                foreach (string suffix in new[] { "B", "C" })
                {
                    Vector3 center = BankPoint(bank, "Box" + suffix), feet = BankPoint(bank, "Operator" + suffix);
                    body.GetComponent<Rigidbody>().position = center; body.transform.position = center;
                    UnityEngine.Physics.SyncTransforms();
                    Assert.That(UnityEngine.Physics.Raycast(feet + Vector3.up * .1f, Vector3.down,
                        out var support, .2f, ~0, QueryTriggerInteraction.Ignore), Is.True, suffix + ": " + feet);
                    Assert.That(support.collider.attachedRigidbody, Is.Null);
                    foreach (float radius in new[] { .35f, .5f })
                    {
                        float height = radius == .5f ? 2 : 1.8f;
                        float sweepRadius = radius + .08f;
                        foreach (var hit in UnityEngine.Physics.OverlapCapsule(feet + Vector3.up * (sweepRadius + .08f),
                            feet + Vector3.up * (height - sweepRadius + .08f), sweepRadius, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (hit is CharacterController) continue;
                            Assert.Fail(suffix + ": pies=" + feet + ";bloqueo=" + hit.name);
                        }
                        Vector3 eye = feet + Vector3.up * (radius == .5f ? 1.68f : 1.65f);
                        Assert.That(UnityEngine.Physics.Raycast(eye, center - eye, out var shot,
                            push.Range, ~0, QueryTriggerInteraction.Ignore), Is.True);
                        Assert.That(shot.collider.GetComponentInParent<ManipulableBody>(), Is.SameAs(body));
                    }
                    var patrol = sentinel.CapturePatrolPoints();
                    for (int i = 0; i < patrol.Length; ++i)
                    {
                        Vector3 start = patrol[i].position, delta = patrol[(i + 1) % patrol.Length].position - start;
                        float t = delta.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(feet - start, delta) / delta.sqrMagnitude) : 0;
                        Assert.That(Vector3.Distance(feet, start + delta * t), Is.GreaterThan(sentinel.Data.DetectionRange + .5f),
                            "El banco de carga no debe atraer a la nueva patrulla de Z1.");
                    }
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        private static Vector3 BankPoint(object bank, string field)
        {
            object point = bank.GetType().GetField(field).GetValue(bank);
            float Value(string axis) => (float)point.GetType().GetField(axis).GetValue(point);
            return new Vector3(Value("X"), Value("Y"), Value("Z"));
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
                        // El salto y la bajada se prueban abajo con CharacterController y la integración real.
                        // Un barrido diagonal entre apoyos cortaría el umbral, aunque el arco lo supere.
                        if (leg.Name == "rodeo_Z1" && (start.y > .5f || end.y > .5f))
                        { start = end; continue; }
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

        [TestCase(.35f, 1.8f, .02f, 0f), TestCase(.5f, 2f, 1f / 64, 0f)]
        [TestCase(.35f, 1.8f, .02f, 60f), TestCase(.5f, 2f, 1f / 64, 60f)]
        public void ContinuousCentralThresholdIsCrossedWithNormalJumpAndBothCapsules(float radius, float height, float dt,
            float settleSeconds)
        {
            EditorSceneManager.OpenScene("Assets/00_Scenes/Campana/N1_Experimento.unity", OpenSceneMode.Single);
            var previousMode = UnityEngine.Physics.simulationMode;
            var registry = new ManipulationRegistry();
            try
            {
                UnityEngine.Physics.simulationMode = SimulationMode.Script;
                var firstBox = Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b.name == "Caja_02");
                for (Transform parent = firstBox.transform; parent; parent = parent.parent) parent.gameObject.SetActive(true);
                // La caja del paso se despeja con un único empuje real; no se omite del cruce.
                foreach (var body in Object.FindObjectsByType<ManipulableBody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (body == firstBox) continue;
                    foreach (var collider in body.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                }
                registry.Register(firstBox);
                var world = new GameObject("QA_tiro_C1").AddComponent<RaycastManipulationWorld>();
                using (var serialized = new SerializedObject(world))
                {
                    serialized.FindProperty("_targetLayers").intValue = 1 << firstBox.gameObject.layer;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                world.Initialize(registry);
                var push = AssetDatabase.LoadAssetAtPath<AbilityData>("Assets/_SO/Gameplay/AbilityData_Empuje.asset");
                var service = new AbilityService(new PlayerId(1), world, push);
                UnityEngine.Physics.SyncTransforms();
                for (int i = 0; i * dt < settleSeconds; ++i) UnityEngine.Physics.Simulate(dt);
                // Mantener cerrado el SentinelGate 1002: el rodeo no puede depender de entrar en SalaB.
                var gate = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Single(b => b && b.name == "Barrera_SalaB"
                        && b.GetType().FullName == "Fracture.Networking.FusionAdapter.SentinelGate");
                using (var serialized = new SerializedObject(gate))
                    Assert.That(serialized.FindProperty("_sentinelEntityId").intValue, Is.EqualTo(1002));
                var barrier = gate.GetComponentInChildren<BoxCollider>();
                Assert.That(barrier.enabled && barrier.gameObject.activeInHierarchy, Is.True);
                Vector3 eye = EquivalenceSequence.FirstBoxFeet + Vector3.up * (radius == .5f ? 1.68f : 1.65f);
                Vector3 aim = EquivalenceContinuousRoute.AimPoint("C1", firstBox.GetComponentInChildren<Collider>().bounds);
                var request = new AbilityRequest(new CommandId(new PlayerId(1), 1, 1), AbilityKind.Push, (aim - eye).normalized);
                Assert.That(service.Simulate(request, eye, (aim - eye).normalized, new SimulationStep(1, dt, 0)).Accepted, Is.True);
                // C1 dispara a los 2,2 s de sus 3 s; el rodeo empieza unos 0,8 s después.
                // Esperar 3 s tras el empuje ocultaba la pose de Caja_02 al iniciar el cruce.
                for (int i = 0; i * dt < .8f; ++i) UnityEngine.Physics.Simulate(dt);
                var actor = new GameObject("QA_cruce_umbral");
                var controller = actor.AddComponent<CharacterController>();
                controller.radius = radius; controller.height = height; controller.center = Vector3.up * height * .5f;
                var data = AssetDatabase.LoadAssetAtPath<PlayerMovementData>("Assets/_SO/Gameplay/PlayerMovementData_Default.asset");
                controller.stepOffset = data.StepOffset; controller.slopeLimit = data.SlopeLimit;
                controller.minMoveDistance = 0; controller.skinWidth = .02f;
                actor.transform.position = EquivalenceContinuousRoute.Waypoints("C1").Last();
                UnityEngine.Physics.SyncTransforms(); controller.Move(Vector3.down * .05f);
                var model = new PlayerMovementModel(data);
                var route = new EquivalenceContinuousRoute();
                var source = new EquivalenceInputSequence("T1", continuous: true); source.ResumeAt(3);
                bool arrived = false; float maxHeight = 0; int jumps = 0;
                for (int tick = 0; tick * dt < EquivalenceContinuousRoute.TravelLimit; ++tick)
                {
                    var step = new SimulationStep((ulong)tick, dt, tick * (double)dt);
                    Vector3 feet = actor.transform.position;
                    arrived = route.Observe(1, "rodeo_Z1", feet, step);
                    if (arrived) break;
                    source.ObserveArrival(step, false);
                    source.Move = EquivalenceContinuousRoute.Steering(feet, route.Destination);
                    Vector3 delta = route.Destination - feet;
                    source.Yaw = Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
                    source.RouteJump = route.Jump;
                    var input = source.Sample(step); if (input.JumpPressed) ++jumps;
                    var displacement = model.Simulate(input, step, controller.isGrounded);
                    var flags = controller.Move(displacement);
                    model.ResolveCollisions((flags & CollisionFlags.Below) != 0, (flags & CollisionFlags.Above) != 0);
                    UnityEngine.Physics.Simulate(dt);
                    maxHeight = Mathf.Max(maxHeight, actor.transform.position.y);
                }
                Assert.That(arrived, Is.True, "Destino=" + route.Destination + ";pies=" + actor.transform.position);
                Assert.That(maxHeight, Is.GreaterThan(.9f));
                Assert.That(jumps, Is.EqualTo(1));
                Assert.That(Mathf.Abs(actor.transform.position.y), Is.LessThanOrEqualTo(.18f));
                Assert.That(source.Failure, Is.Null);
                Assert.That(barrier.enabled && barrier.gameObject.activeInHierarchy, Is.True);
            }
            finally
            {
                registry.Dispose(); UnityEngine.Physics.simulationMode = previousMode;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [TestCase("C1", "Caja_02"), TestCase("C2_impacto", "Caja_03"), TestCase("C3", "Caja_01")]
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
                    Vector3 direction = EquivalenceContinuousRoute.AimPoint(stage, body.GetComponentInChildren<Collider>().bounds, origin) - origin;
                    Assert.That(UnityEngine.Physics.Raycast(origin, direction.normalized, out var hit, 10,
                        ~0, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(hit.collider.GetComponentInParent<ManipulableBody>(), Is.SameAs(body));
                }
            }
            finally { EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); }
        }

        [TestCase("T1", "C2_impacto", "Caja_03")]
        [TestCase("T1", "C1", "Caja_02")]
        [TestCase("T3", "C1_gravedad", "Caja_02")]
        [TestCase("T12b", "gravedad_0", "Caja_02")]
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
                Vector3 direction = (leg.Target == "C1" ? EquivalenceContinuousRoute.AimPoint("C1", collider.bounds) : collider.bounds.center) - origin;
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
                Assert.That(speed, Is.EqualTo(8f), "Push D-063: min(100 N·s / 10 kg, 8 m/s).");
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
