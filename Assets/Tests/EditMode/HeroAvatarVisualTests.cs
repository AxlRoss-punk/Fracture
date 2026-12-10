using Fracture.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>D-070: héroe C2 animado en el avatar de red (solo presentación).</summary>
    public sealed class HeroAvatarVisualTests
    {
        private const string AvatarPath = "Assets/02_Prefabs/Avatar_Red.prefab";
        private const string AvatarB2Path = "Assets/02_Prefabs/D058/Avatar_Red_D058_B2.prefab";

        [Test]
        public void SpeedIgnoresVerticalMotionAndConverges()
        {
            float speed = 0f;
            for (int i = 0; i < 240; i++)
                speed = HeroAvatarVisual.Step(speed, Vector3.zero, new Vector3(0.075f, 3f, 0f), 1f / 60f, 0.85f, 9f, 2f);
            Assert.That(speed, Is.EqualTo(4.5f).Within(0.01f));
        }

        [Test]
        public void TeleportIsNotLocomotionSpikesAreCappedAndZeroDeltaKeepsSpeed()
        {
            Assert.That(HeroAvatarVisual.Step(3f, Vector3.zero, new Vector3(5f, 0f, 0f), 1f / 60f, 0.85f, 9f, 2f), Is.EqualTo(0f));
            // Pico de fotograma corto (0,09 m en 5 ms = 18 m/s): se acota a 9 y no reinicia el ciclo.
            float s = HeroAvatarVisual.Step(4.5f, Vector3.zero, new Vector3(0.09f, 0f, 0f), 0.005f, 0.85f, 9f, 2f);
            Assert.That(s, Is.GreaterThan(4.5f).And.LessThanOrEqualTo(9f));
            Assert.That(HeroAvatarVisual.Step(3f, Vector3.zero, Vector3.one, 0f, 0.85f, 9f, 2f), Is.EqualTo(3f));
            // Fotograma lento (0,5 s a 4,5 m/s = 2,25 m) no es un reposicionamiento.
            Assert.That(HeroAvatarVisual.Step(0f, Vector3.zero, new Vector3(0f, 0f, 2.25f), 0.5f, 0.85f, 9f, 2f), Is.GreaterThan(4f));
        }

        [Test]
        public void FitScaleReachesTargetHeightAndGuardsDegenerateMesh()
        {
            Assert.That(HeroAvatarVisual.FitScale(0.9f, 1.8f), Is.EqualTo(2f).Within(1e-5f));
            Assert.That(HeroAvatarVisual.FitScale(0f, 1.8f), Is.EqualTo(1f));
        }

        [Test]
        public void PlaybackRateSpeedsUpOnlyWhenSprinting()
        {
            Assert.That(HeroAvatarVisual.PlaybackRate(0f, 3.5f), Is.EqualTo(1f));
            Assert.That(HeroAvatarVisual.PlaybackRate(7f, 3.5f), Is.EqualTo(2f));
            Assert.That(HeroAvatarVisual.PlaybackRate(20f, 3.5f), Is.EqualTo(2f));
        }

        [TestCase(AvatarPath)]
        [TestCase(AvatarB2Path)]
        public void NetworkAvatarsCarryConfiguredHero(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, path);
            var visual = prefab.GetComponent<HeroAvatarVisual>();
            Assert.That(visual, Is.Not.Null, path + " sin HeroAvatarVisual");
            var so = new SerializedObject(visual);
            Assert.That(so.FindProperty("_heroPrefab").objectReferenceValue, Is.Not.Null);
            var controller = so.FindProperty("_controller").objectReferenceValue as RuntimeAnimatorController;
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.animationClips.Length, Is.GreaterThanOrEqualTo(3), "reposo, andar y correr");
            Assert.That(so.FindProperty("_placeholder").objectReferenceValue, Is.Not.Null);
        }

        [Test]
        public void PresentBuildsHeroHidesCapsuleAndFirstPersonOnlyCastsShadow()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPath);
            var go = Object.Instantiate(source);
            try
            {
                var visual = go.GetComponent<HeroAvatarVisual>();
                var capsule = go.GetComponent<MeshRenderer>();
                visual.Present(true);
                Assert.That(visual.HasHero, Is.True);
                Assert.That(capsule.enabled, Is.False);
                var hero = go.transform.Find("Heroe_C2");
                Assert.That(hero, Is.Not.Null);
                Assert.That(hero.GetComponentsInChildren<Collider>(true), Is.Empty);
                foreach (var r in hero.GetComponentsInChildren<Renderer>(true))
                    Assert.That(r.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly));
                Bounds b = default; bool any = false;
                foreach (var r in hero.GetComponentsInChildren<Renderer>(true))
                { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                Assert.That(b.size.y, Is.EqualTo(1.8f).Within(0.05f));
                Assert.That(b.min.y - go.transform.position.y, Is.EqualTo(-1f).Within(0.05f), "pies en la base de la cápsula");
                visual.Present(false);
                foreach (var r in hero.GetComponentsInChildren<Renderer>(true))
                    Assert.That(r.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.On));
                int heroes = 0;
                foreach (Transform child in go.transform) if (child.name == "Heroe_C2") heroes++;
                Assert.That(heroes, Is.EqualTo(1), "el héroe se crea una sola vez");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
