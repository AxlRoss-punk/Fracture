using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>D-067: límites de los modelos Tripo y piezas de presentación (A1, A5, A7, A8).</summary>
    public sealed class PulidoD067Tests
    {
        private const string Folder = "Assets/06_Models/Tripo/Pulido_D067/";
        private static readonly string[] Models =
            { "SaveTerminal", "Stabilizer", "PortalFrame", "DeviceBase", "PartA", "PartB", "PartC", "FpArms" };

        [Test] public void TripoModelsStayWithinFaceLimitAndHaveNoColliders()
        {
            foreach (var name in Models)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + "_D067.fbx");
                Assert.That(root, Is.Not.Null, name);
                int triangles = root.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f => f.sharedMesh).Sum(f => f.sharedMesh.triangles.Length / 3);
                Assert.That(triangles, Is.InRange(1, 6000), name + " triángulos");
                Assert.That(root.GetComponentsInChildren<Collider>(true), Is.Empty, name + " sin colisión");
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + "_D067_basecolor.jpg");
                Assert.That(tex, Is.Not.Null, name + " textura");
                Assert.That(Mathf.Max(tex.width, tex.height), Is.LessThanOrEqualTo(1024), name + " textura 1024");
            }
        }
        [Test] public void GameOverOverlayShowsLargeCenteredTitle()
        {
            var host = new GameObject("host");
            try
            {
                var overlay = GameOverOverlay.Create(host.transform);
                Assert.That(overlay.Visible, Is.False);
                overlay.Show("Nueva N1 con 3 vidas en 5 s");
                Assert.That(overlay.Visible, Is.True);
                Assert.That(overlay.Title, Is.EqualTo("GAME OVER"));
                var title = overlay.GetComponentsInChildren<TMPro.TMP_Text>(true).First(t => t.text == "GAME OVER");
                Assert.That(title.fontSize, Is.GreaterThanOrEqualTo(100f));
                Assert.That(title.alignment, Is.EqualTo(TMPro.TextAlignmentOptions.Center));
                overlay.Hide(); Assert.That(overlay.Visible, Is.False);
            }
            finally { Object.DestroyImmediate(host); }
        }
        [Test] public void StoryBackdropKeysAndDarkFallback()
        {
            Assert.That(StoryBackdropTable.Keys, Is.EqualTo(new[] { "intro", "n1", "n2", "n3", "final" }));
            Assert.That(StoryBackdropTable.ForLevel(LevelId.N2), Is.EqualTo("n2"));
            Assert.That(StoryBackdropTable.ForLevel(LevelId.None), Is.EqualTo("intro"));
            var host = new GameObject("host");
            try
            {
                var backdrop = StoryBackdrop.Create(host.transform);
                backdrop.Show("clave_inexistente_d067");
                Assert.That(backdrop.Visible, Is.True);
                Assert.That(backdrop.HasImage, Is.False, "sin imagen: fondo oscuro");
                var image = backdrop.GetComponentInChildren<UnityEngine.UI.RawImage>(true);
                Assert.That(image.color, Is.EqualTo(StoryBackdrop.Fallback));
            }
            finally { Object.DestroyImmediate(host); }
        }
        [Test] public void PortalGlowIsDiscreteAndPeriodic()
        {
            for (float t = 0; t < 5; t += .1f)
                Assert.That(PortalGlowPulse.Alpha(t, 2.4f, .18f, .42f), Is.InRange(.18f - 1e-4f, .42f + 1e-4f));
            Assert.That(PortalGlowPulse.Alpha(0f, 2.4f, .18f, .42f), Is.EqualTo(PortalGlowPulse.Alpha(2.4f, 2.4f, .18f, .42f)).Within(1e-4f));
        }
        [Test] public void FirstPersonArmsOnlyInActiveLocalCamera()
        {
            var cam = new GameObject("cam").AddComponent<Camera>();
            try
            {
                Assert.That(LocalViewOnlyVisual.IsLocalView(null), Is.False);
                cam.enabled = false;
                Assert.That(LocalViewOnlyVisual.IsLocalView(cam), Is.False, "cámara del otro jugador");
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
        }
    }
}
