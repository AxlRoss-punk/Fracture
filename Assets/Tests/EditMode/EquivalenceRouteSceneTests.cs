using System.Linq;
using Fracture.Physics;
using Fracture.QA;
using NUnit.Framework;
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
        public void ContinuousS1LateInterceptSweepsSerializedStaticsAndSeesProxyBox(bool proxy)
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
                Assert.That(box.center, Is.EqualTo(new Vector3(-1, .5f, 24)), "Usar la caja serializada, sin recolocarla.");
                Assert.That(EquivalenceContinuousRoute.TryIntercept(new Vector3(-1.358f, .083f, 26.912f),
                    new Vector3(-1.212f, 0, -3.602f), Fracture.Contracts.SentinelState.Chase,
                    box.center, feet, 8, .95f, .3f, EquivalenceContinuousRoute.ImpactFlightLimit, out var end, aim), Is.True);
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
