using System.Globalization;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class PlayerStatusPresentationTests
    {
        private static PlayerLifeSnapshot Life(PlayerLifeState state, double grace = 0d, bool blocked = false)
            => new PlayerLifeSnapshot(new PlayerId(1), state, 1, 1.5, grace, blocked);

        [Test]
        public void DownedBlockedAndGraceUseSnapshotAndClock()
        {
            Assert.That(PlayerStatusPresentation.Format(Life(PlayerLifeState.Downed), default, default, 0),
                Is.EqualTo("Derribado — reapareciendo…"));
            Assert.That(PlayerStatusPresentation.Format(Life(PlayerLifeState.Downed, blocked: true), default, default, 0),
                Is.EqualTo("Reaparición bloqueada — mantén R 4 s para reiniciar"));
            Assert.That(PlayerStatusPresentation.Format(Life(PlayerLifeState.Active, 2), default, default, 1), Is.EqualTo("Protegido"));
            Assert.That(PlayerStatusPresentation.Format(Life(PlayerLifeState.Active, 2), default, default, 2), Is.Empty);
        }

        [Test]
        public void RetryShowsReleaseOnlyWhenCheckpointThresholdIsReached()
        {
            string before = PlayerStatusPresentation.Format(default, default, new RetrySnapshot(true, false, 1, 1.5f, 4), 0);
            string ready = PlayerStatusPresentation.Format(default, default, new RetrySnapshot(true, false, 1.5, 1.5f, 4), 0);
            Assert.That(before, Does.Not.Contain("Suelta:"));
            Assert.That(ready, Does.Contain("Suelta: volver al checkpoint"));
            Assert.That(ready, Does.Contain("Mantén: reiniciar misión"));
            Assert.That(ready, Does.Contain("1,5 / 4,0 s"));
        }

        [TestCase("en-US")]
        [TestCase("es-ES")]
        public void RetryUsesCommaDecimalRegardlessOfCurrentCulture(string culture)
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                Assert.That(PlayerStatusPresentation.Format(default, default, new RetrySnapshot(true, false, 0, 1.5f, 4), 0),
                    Is.EqualTo("Mantén R: volver al checkpoint / Mantén: reiniciar misión (0,0 / 4,0 s)"));
                Assert.That(PlayerStatusPresentation.Format(default, default, new RetrySnapshot(true, false, 1.8, 1.5f, 4), 0),
                    Is.EqualTo("Suelta: volver al checkpoint / Mantén: reiniciar misión (1,8 / 4,0 s)"));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [Test]
        public void VictoryOverridesDownedBlockedAndRetryAndUsesFrozenTime()
        {
            var mission = new MissionSnapshot(default(ObjectiveSnapshot), default(ObjectiveSnapshot), 1, true, 125.9);
            Assert.That(PlayerStatusPresentation.Format(Life(PlayerLifeState.Downed, blocked: true), mission,
                new RetrySnapshot(true, false, 2, 1.5f, 4), 1000),
                Is.EqualTo("Misión completada — 02:05 — Pulsa R para jugar de nuevo"));
        }
    }
}
