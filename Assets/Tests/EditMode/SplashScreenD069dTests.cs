using Fracture.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.Tests.EditMode
{
    public sealed class SplashScreenD069dTests
    {
        [Test]
        public void BarFillsLinearlyInFiveSeconds()
        {
            Assert.AreEqual(5f, SplashScreen.Duration);
            Assert.AreEqual(0f, SplashScreen.BarProgress(0f));
            Assert.AreEqual(.5f, SplashScreen.BarProgress(2.5f), 1e-5f);
            Assert.AreEqual(1f, SplashScreen.BarProgress(5f));
            Assert.AreEqual(1f, SplashScreen.BarProgress(9f));
            Assert.AreEqual(0f, SplashScreen.BarProgress(-1f));
        }

        [Test]
        public void StaysOpaqueUntilBarIsFullThenFades()
        {
            Assert.AreEqual(1f, SplashScreen.Alpha(4.9f));
            Assert.AreEqual(1f, SplashScreen.Alpha(5f));
            Assert.Less(SplashScreen.Alpha(5f + SplashScreen.FadeTime * .5f), 1f);
            Assert.AreEqual(0f, SplashScreen.Alpha(5f + SplashScreen.FadeTime));
            Assert.IsFalse(SplashScreen.Finished(5f));
            Assert.IsTrue(SplashScreen.Finished(5f + SplashScreen.FadeTime));
        }

        [Test]
        public void HeroRunsWhileLoadingAndStopsWhenFull()
        {
            float max = 0f;
            for (float t = 0f; t < SplashScreen.Duration; t += .05f)
            {
                float bob = SplashScreen.RunnerBob(t);
                Assert.That(bob, Is.InRange(0f, SplashScreen.RunnerBobHeight));
                max = Mathf.Max(max, bob);
            }
            Assert.Greater(max, SplashScreen.RunnerBobHeight * .9f, "el héroe rebota al correr");
            Assert.AreEqual(0f, SplashScreen.RunnerBob(SplashScreen.Duration));
            Assert.AreEqual(0f, SplashScreen.RunnerTilt(SplashScreen.Duration));
            Assert.IsNotNull(Resources.Load<Texture>(SplashScreen.RunnerPath));
        }

        [Test]
        public void CoverImageShipsInResources()
        {
            var tex = Resources.Load<Texture>(SplashScreen.ImagePath);
            Assert.IsNotNull(tex);
            Assert.Greater(tex.width, tex.height);
        }

        [Test]
        public void CreatedSplashBlocksClicksAdvancesAndDestroysItself()
        {
            var s = SplashScreen.Create(null);
            try
            {
                Assert.IsTrue(s.HasImage);
                Assert.IsTrue(s.HasRunner);
                var canvas = s.GetComponentInChildren<Canvas>();
                Assert.AreEqual(SplashScreen.SortingOrder, canvas.sortingOrder);
                var group = s.GetComponentInChildren<CanvasGroup>();
                Assert.IsTrue(group.blocksRaycasts);
                s.Advance(2.5f);
                Assert.AreEqual(.5f, s.Progress, 1e-5f);
                Assert.AreEqual(1f, group.alpha);
                s.Advance(2.6f);
                Assert.IsFalse(group.blocksRaycasts, "durante el desvanecimiento el menú recibe clics");
                s.Advance(SplashScreen.FadeTime);
                Assert.IsTrue(s == null, "la portada se destruye al terminar");
            }
            finally { if (s) Object.DestroyImmediate(s.gameObject); }
        }
    }
}
