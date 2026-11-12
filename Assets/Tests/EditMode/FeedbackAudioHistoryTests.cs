using System.Collections.Generic;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class FeedbackAudioHistoryTests
    {
        [TestCase(false), TestCase(true)]
        public void LateJoinDoesNotReplayObjectivesVictoryLivesOrAbilities(bool completed)
        {
            var history = new FeedbackAudioHistory();
            var sounds = new List<SoundCue>();
            history.Observe(3, true, true, completed, true, 12, 500, 600, sounds.Add);
            history.Observe(3, true, true, completed, true, 12, 500, 600, sounds.Add);
            Assert.That(sounds, Is.Empty);
        }

        [Test]
        public void RestartRebasesEveryChannelSilentlyAndSubsequentEventsSoundOnce()
        {
            var history = new FeedbackAudioHistory();
            var sounds = new List<SoundCue>();
            history.Observe(0, true, true, true, true, 4, 100, 200, sounds.Add);
            history.Observe(1, false, false, false, false, 5, 0, 0, sounds.Add);
            Assert.That(sounds, Is.Empty, "Reinicio no reproduce reaparición ni recargas antiguas.");
            history.Observe(1, true, false, false, false, 5, 300, 400, sounds.Add);
            history.Observe(1, true, false, false, false, 5, 300, 400, sounds.Add);
            Assert.That(sounds, Is.EqualTo(new[] { SoundCue.Activate, SoundCue.Push, SoundCue.Gravity }));
        }

        [Test]
        public void ResetAfterMissingAvatarOrDisabledAudioDoesNotReplayMissedSounds()
        {
            var history = new FeedbackAudioHistory();
            var sounds = new List<SoundCue>();
            history.Observe(0, false, false, false, false, 1, 0, 0, sounds.Add);
            history.Reset();
            history.Observe(0, true, true, true, false, 8, 80, 90, sounds.Add);
            Assert.That(sounds, Is.Empty);
        }

        [Test]
        public void LifeGenerationStillReportsRespawnWithoutIntermediateDownedSnapshot()
        {
            var history = new FeedbackAudioHistory();
            var sounds = new List<SoundCue>();
            history.Observe(0, false, false, false, false, 1, 0, 0, sounds.Add);
            history.Observe(0, false, false, false, false, 2, 0, 0, sounds.Add);
            history.Observe(0, false, false, false, true, 3, 0, 0, sounds.Add);
            history.Observe(0, true, true, true, false, 4, 0, 0, sounds.Add);
            Assert.That(sounds, Is.EqualTo(new[] { SoundCue.Respawn, SoundCue.Down, SoundCue.Activate, SoundCue.Victory, SoundCue.Respawn }));
        }
    }
}
