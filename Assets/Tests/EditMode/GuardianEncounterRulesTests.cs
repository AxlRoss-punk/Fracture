using Fracture.AI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class GuardianEncounterRulesTests
    {
        [Test]
        public void NewEncounterWaitsUntilFirstValidReceiverCapture()
        {
            var rules = new GuardianEncounterRules();
            Assert.That(rules.IsReleased, Is.False);
            for (int step = 0; step < 500; ++step) rules.Advance(false);
            Assert.That(rules.IsReleased, Is.False);
            rules.Advance(true); Assert.That(rules.IsReleased, Is.True);
        }
        [Test]
        public void RemovalRespawnAndRepeatedCapturesDoNotRestartEncounter()
        {
            var rules = new GuardianEncounterRules(); rules.Advance(true);
            foreach (bool capture in new[] { false, false, true, false })
            { rules.Advance(capture); Assert.That(rules.IsReleased, Is.True); }
            Assert.That(new GuardianEncounterRules().IsReleased, Is.False, "R completo crea otra instancia.");
        }
        [Test]
        public void OfflineAndHostReleaseAtSameSampleWithoutAProxyClock()
        {
            var offline = new GuardianEncounterRules(); var host = new GuardianEncounterRules();
            for (int step = 0; step < 500; ++step)
            {
                bool captured = step == 147;
                offline.Advance(captured); host.Advance(captured);
                Assert.That(offline.IsReleased, Is.EqualTo(step >= 147).And.EqualTo(host.IsReleased));
            }
        }
    }
}
