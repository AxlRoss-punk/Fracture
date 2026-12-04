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

        [TestCase("VictoryCountdown"), TestCase("Loading")]
        public void ExplicitControlAndQuitAtCanCoexist(string phase)
        {
            var qa = new CampaignQaCommandLine(Join(Args(), new[] {
                CampaignQaCommandLine.ControlFlag, "QA_Salida/control.txt", CampaignQaCommandLine.QuitAtFlag, phase }));
            Assert.That(qa.IsValid, Is.True, qa.Error);
            Assert.That(qa.QuitAt, Is.EqualTo(phase));
            Assert.That(qa.TryTake(out _, out _), Is.True);
            Assert.That(qa.RearmForQa(CampaignQaAction.Continue), Is.True);
            Assert.That(qa.TryTake(out var action, out _), Is.True);
            Assert.That(action, Is.EqualTo(CampaignQaAction.Continue));
            Assert.That(qa.TryTake(out _, out _), Is.False);
            Assert.That(qa.ProgressKey, Is.EqualTo(Key));
        }

        [Test]
        public void OrdinaryCampaignCannotRearm()
        {
            var qa = new CampaignQaCommandLine(Args());
            Assert.That(qa.TryTake(out _, out _), Is.True);
            Assert.That(qa.RearmForQa(CampaignQaAction.New), Is.False);
            Assert.That(qa.TryTake(out _, out _), Is.False);
        }

        [TestCase("Playing"), TestCase("loading"), TestCase("")]
        public void UnsupportedQuitPhaseFailsClosed(string phase) =>
            Invalid(Join(Args(), new[] { CampaignQaCommandLine.QuitAtFlag, phase }));

        [TestCase(CampaignQaCommandLine.ControlFlag), TestCase(CampaignQaCommandLine.QuitAtFlag)]
        public void ControlOptionsCannotEnablePartialOrDuplicatedLaunch(string flag)
        {
            Invalid(new[] { flag });
            Invalid(new[] { flag, "Loading" });
            var extra = new[] { flag, flag == CampaignQaCommandLine.QuitAtFlag ? "Loading" : "QA_Salida/c.txt" };
            Invalid(Join(Join(Args(), extra), extra));
        }

        [Test]
        public void DeferredJoinWaitsForExplicitCommandAndSoloDoesNotEnableAPlan()
        {
            var args = Join(Args("join"), new[] { CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt",
                CampaignQaCommandLine.DeferFlag, CampaignQaCommandLine.SoloFlag, CampaignQaCommandLine.WindowFlag, "3000" });
            var qa = new CampaignQaCommandLine(args);
            Assert.That(qa.IsValid, Is.True, qa.Error);
            Assert.That(qa.Solo, Is.True);
            Assert.That(qa.WindowMilliseconds, Is.EqualTo(3000));
            Assert.That(qa.TryTake(out _, out _), Is.False);
            Assert.That(qa.RearmForQa(CampaignQaAction.Join), Is.True);
            Assert.That(qa.TryTake(out var action, out _), Is.True);
            Assert.That(action, Is.EqualTo(CampaignQaAction.Join));
            Assert.That(EquivalenceArguments.TryParse(args, out _, out var noRunError), Is.False);
            Assert.That(noRunError, Is.Null);
        }

        [Test]
        public void EveryControllerFlagIsKnownToT1Parser()
        {
            // Regresión (builds j y v): cada opción nueva del controlador rompía T1 con
            // «Argumento QA desconocido» hasta añadirla a mano en EquivalenceArguments.
            foreach (var field in typeof(CampaignQaCommandLine).GetFields(
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
            {
                if (!field.IsLiteral || !field.Name.EndsWith("Flag")) continue;
                string flag = (string)field.GetRawConstantValue();
                if (flag == CampaignQaCommandLine.CampaignFlag || flag == CampaignQaCommandLine.ProgressFlag) continue;
                bool isSwitch = flag == CampaignQaCommandLine.DeferFlag || flag == CampaignQaCommandLine.SoloFlag
                    || flag == CampaignQaCommandLine.OfflineFlag;
                var extra = isSwitch ? new[] { flag } : new[] { flag, "valor" };
                var args = Join(Join(Args(), extra), new[] { "-fracture-qa-run", "T1", "-fracture-qa-out", "QA_Salida/Q", "-fracture-qa-id", "q" });
                Assert.That(EquivalenceArguments.TryParse(args, out var plan, out var error), Is.True, flag + ": " + error);
                Assert.That(plan.Scenario, Is.EqualTo("T1"), flag);
            }
        }

        [Test]
        public void ControllerOptionsDoNotBreakT1Plan()
        {
            // Regresión build F5-lote2127j: «Argumento QA desconocido: -fracture-qa-control» impedía T1.
            var args = Join(Args(), new[] { CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt",
                CampaignQaCommandLine.QuitAtFlag, "Loading", CampaignQaCommandLine.DeferFlag, CampaignQaCommandLine.SoloFlag,
                CampaignQaCommandLine.WindowFlag, "12000", CampaignQaCommandLine.WindowAtFlag, "VictoryCountdown",
                "-fracture-qa-run", "T1", "-fracture-qa-out", "QA_Salida/Q5", "-fracture-qa-id", "q5" });
            Assert.That(EquivalenceArguments.TryParse(args, out var plan, out var error), Is.True, error);
            Assert.That(plan.Scenario, Is.EqualTo("T1"));
            Assert.That(plan.Output.Replace('\\', '/'), Does.EndWith("QA_Salida/Q5"));
            Assert.That(new CampaignQaCommandLine(args).IsValid, Is.True);
        }

        [TestCase(CampaignQaCommandLine.DeferFlag), TestCase(CampaignQaCommandLine.SoloFlag)]
        public void SwitchesRequireExplicitControlAndCannotBeRepeated(string flag)
        {
            Invalid(new[] { flag });
            Invalid(Join(Args(), new[] { flag }));
            Invalid(Join(Args(), new[] { CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt", flag, flag }));
        }

        [TestCase("-1"), TestCase("30001"), TestCase("1.5"), TestCase("+1"), TestCase(""), TestCase("abc")]
        public void ArtificialWindowIsBoundedAndRequiresControl(string value) =>
            Invalid(Join(Args(), new[] { CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt", CampaignQaCommandLine.WindowFlag, value }));

        [TestCase("0", 0), TestCase("5000", 5000), TestCase("12000", 12000), TestCase("30000", 30000)]
        public void ArtificialWindowAcceptsBounds(string value, int expected)
        {
            var qa = new CampaignQaCommandLine(Join(Args(), new[] { CampaignQaCommandLine.ControlFlag,
                "QA_Salida/c.txt", CampaignQaCommandLine.WindowFlag, value }));
            Assert.That(qa.IsValid, Is.True, qa.Error);
            Assert.That(qa.WindowMilliseconds, Is.EqualTo(expected));
            Assert.That(qa.WindowAt, Is.EqualTo("Loading"));
        }

        [TestCase("Loading"), TestCase("VictoryCountdown")]
        public void ExplicitWindowTargetWorksWithoutEnablingT1(string phase)
        {
            var args = Join(Args(), new[] { CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt",
                CampaignQaCommandLine.WindowFlag, "12000", CampaignQaCommandLine.WindowAtFlag, phase });
            var qa = new CampaignQaCommandLine(args);
            Assert.That(qa.IsValid, Is.True, qa.Error);
            Assert.That(qa.WindowAt, Is.EqualTo(phase));
            Assert.That(EquivalenceArguments.TryParse(args, out _, out var error), Is.False);
            Assert.That(error, Is.Null);
            Invalid(Join(args, new[] { CampaignQaCommandLine.WindowAtFlag, phase }));
        }

        [TestCase("Playing"), TestCase("loading"), TestCase("")]
        public void InvalidWindowTargetFailsClosed(string phase) => Invalid(Join(Args(), new[] {
            CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt", CampaignQaCommandLine.WindowFlag, "12000",
            CampaignQaCommandLine.WindowAtFlag, phase }));

        [Test]
        public void WindowTargetRequiresControlAndDuration()
        {
            Invalid(new[] { CampaignQaCommandLine.WindowAtFlag });
            Invalid(Join(Args(), new[] { CampaignQaCommandLine.WindowAtFlag, "Loading" }));
            Invalid(Join(Args(), new[] { CampaignQaCommandLine.ControlFlag, "QA_Salida/c.txt",
                CampaignQaCommandLine.WindowAtFlag, "Loading" }));
            Invalid(Join(Args(), new[] { CampaignQaCommandLine.WindowFlag, "12000" }));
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
