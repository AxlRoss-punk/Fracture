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
    }
}
