using System;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignQaCommandLineTests
    {
        private const string Key = "fracture.qa.campaign.q2.Host";
        private static string[] Args(string action = "new", string key = Key) => new[]
            { "game.exe", CampaignQaCommandLine.CampaignFlag, action, " sala Q2 ", CampaignQaCommandLine.ProgressFlag, key };

        [TestCase("new", CampaignQaAction.New), TestCase("continue", CampaignQaAction.Continue), TestCase("join", CampaignQaAction.Join)]
        public void ParsesModeRoomAndIsolatedKey(string action, CampaignQaAction expected)
        {
            var qa = new CampaignQaCommandLine(Args(action));
            Assert.That(qa.IsValid, Is.True, qa.Error);
            Assert.That(qa.Action, Is.EqualTo(expected));
            Assert.That(qa.Room, Is.EqualTo("sala Q2"));
            Assert.That(qa.ResolveProgressKey("otra"), Is.EqualTo(Key));
        }

        [Test]
        public void ConsumptionSurvivesClearingAndConsumingArrivalWithoutLosingKey()
        {
            var qa = new CampaignQaCommandLine(Args());
            CampaignLaunch.Clear();
            Assert.That(qa.TryTake(out _, out _), Is.True);
            CampaignLaunch.Set(new CampaignLaunchContext(Guid.NewGuid(), "fracture", LevelId.N1));
            Assert.That(CampaignLaunch.TryConsume("fracture", LevelId.N1, out _), Is.True);
            CampaignLaunch.Clear();
            Assert.That(qa.TryTake(out _, out _), Is.False);
            Assert.That(qa.ResolveProgressKey(null), Is.EqualTo(Key));
        }

        [TestCase(null), TestCase("fracture.campaign.progress.v1"), TestCase("fracture.qa.campaign.scene")]
        public void AbsentOptionsPreserveConfiguredKey(string configured)
        {
            foreach (var args in new[] { null, new string[0], new[] { "game.exe", "-batchmode" } })
            {
                var qa = new CampaignQaCommandLine(args);
                Assert.That(qa.Requested, Is.False);
                Assert.That(qa.Error, Is.Null);
                Assert.That(qa.ResolveProgressKey(configured), Is.EqualTo(configured));
                Assert.That(qa.TryTake(out _, out _), Is.False);
            }
        }

        [TestCase(""), TestCase(" "), TestCase("fracture.campaign.progress.v1"), TestCase("fracture.qa.campaign.")]
        [TestCase("fracture.qa.campaign.x/y"), TestCase("fracture.qa.campaign.x\ny"), TestCase("fracture.qa.campaign.á")]
        public void InvalidOrProductionKeyFailsClosed(string key) => Invalid(Args(key: key));

        [Test]
        public void RejectsOversizedKey() => Invalid(Args(key: Key + new string('x', 160)));

        [TestCase("New"), TestCase("host"), TestCase("offline"), TestCase("")]
        public void RejectsUnknownMode(string action) => Invalid(Args(action));

        [TestCase(""), TestCase(" "), TestCase("-logFile"), TestCase("sala\nQ2")]
        public void RejectsInvalidRoom(string room)
        { var args = Args(); args[3] = room; Invalid(args); }

        [Test]
        public void MissingValuesDuplicatesAndPartialOptionsFailClosed()
        {
            foreach (var args in new[] {
                new[] { CampaignQaCommandLine.CampaignFlag },
                new[] { CampaignQaCommandLine.CampaignFlag, "new" },
                new[] { CampaignQaCommandLine.CampaignFlag, "new", "sala" },
                new[] { CampaignQaCommandLine.ProgressFlag, Key },
                new[] { CampaignQaCommandLine.CampaignFlag, "join", "sala", CampaignQaCommandLine.ProgressFlag },
                Join(Args(), new[] { CampaignQaCommandLine.ProgressFlag, Key }),
                Join(Args(), new[] { CampaignQaCommandLine.CampaignFlag, "join", "otra" }) }) Invalid(args);
        }

        [TestCase("-fracture-host"), TestCase("-fracture-join"), TestCase("-fracture-individual"), TestCase("-fracture-scene")]
        public void MixedLegacyLaunchCannotBypassCampaignValidation(string legacy)
        {
            var args = Join(Args(), new[] { legacy, "sala" });
            Invalid(args);
            SessionLaunch.Set(SessionRole.None, null);
            Assert.That(SessionLaunch.QueueCommandLine(args), Is.False);
            Assert.That(SessionLaunch.HasPending, Is.False);
        }

        [Test]
        public void KeyCanPrecedeModeAndUnityOptionsAreIgnored()
        {
            var qa = new CampaignQaCommandLine(new[] { "-logFile", "qa.log", CampaignQaCommandLine.ProgressFlag, Key,
                CampaignQaCommandLine.CampaignFlag, "join", "sala", "-batchmode" });
            Assert.That(qa.IsValid, Is.True, qa.Error);
        }

        [Test]
        public void CampaignAndT1OptionsCanCoexistWithoutEnablingT1Implicitly()
        {
            Assert.That(EquivalenceArguments.TryParse(Args(), out _, out var error), Is.False);
            Assert.That(error, Is.Null);
            var args = Join(Args(), new[] { "-fracture-qa-run", "T1", "-fracture-qa-peer-run", "Quieto",
                "-fracture-qa-out", "QA_Salida/Q2", "-fracture-qa-id", "q2", "-batchmode" });
            Assert.That(EquivalenceArguments.TryParse(args, out var plan, out error), Is.True, error);
            Assert.That(plan.Scenario, Is.EqualTo("T1"));
            Assert.That(plan.Teleport, Is.False);
            Assert.That(new CampaignQaCommandLine(args).IsValid, Is.True);
        }

        private static void Invalid(string[] args)
        {
            var qa = new CampaignQaCommandLine(args);
            Assert.That(qa.Requested, Is.True);
            Assert.That(qa.Error, Is.Not.Empty);
            Assert.That(qa.TryTake(out _, out _), Is.False);
            Assert.Throws<InvalidOperationException>(() => qa.ResolveProgressKey("fracture.campaign.progress.v1"));
        }
        private static string[] Join(string[] left, string[] right)
        { var result = new string[left.Length + right.Length]; left.CopyTo(result, 0); right.CopyTo(result, left.Length); return result; }
    }
}
