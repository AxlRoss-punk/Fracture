using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class MagnetismQaSequenceTests
    {
        [TestCase("banco-host", .02f, 2, 1, 1)]
        [TestCase("banco-cliente", .02f, 1, 0, 0)]
        [TestCase("banco-host", 1f / 60, 2, 1, 1)]
        [TestCase("banco-cliente", 1f / 60, 1, 0, 0)]
        public void NormalInputCarriesEachActionOnceAndRepeatedPollIsIdempotent(string script, float dt, int shots, int removes, int resets)
        {
            var source = new MagnetismQaSequence(script) { Armed = true, Approach = Vector2.up };
            int fires = 0, removals = 0, restarts = 0;
            for (ulong tick = 0; tick * dt < 22; ++tick)
            {
                var step = new SimulationStep(tick, dt, 100 + tick * (double)dt);
                var input = source.Sample(step);
                Assert.That(source.Sample(step), Is.EqualTo(input));
                Assert.That(input.SelectedAbility, Is.EqualTo(AbilityKind.Magnetism));
                if (input.AbilityPressed) { ++fires; Assert.That(input.MagneticPolarity, Is.EqualTo(MagneticPolarity.Negative)); }
                if (input.MagnetismRemovePressed) ++removals;
                if (input.MagnetismResetPressed) ++restarts;
                Assert.That(input.JumpPressed || input.RetryHeld || input.InteractHeld, Is.False);
                if (source.Time >= 3 || script == "banco-cliente") Assert.That(input.Move, Is.EqualTo(Vector2.zero));
            }
            Assert.That(fires, Is.EqualTo(shots)); Assert.That(removals, Is.EqualTo(removes)); Assert.That(restarts, Is.EqualTo(resets));
        }
        [Test]
        public void UnarmedClockCannotSpendActionsWhileWaitingForPeer()
        {
            var source = new MagnetismQaSequence("banco-cliente");
            Assert.That(source.Sample(new SimulationStep(999, .02f, 999)).AbilityPressed, Is.False);
            source.Armed = true;
            source.Sample(new SimulationStep(1000, .02f, 1000));
            Assert.That(source.Time, Is.Zero);
            Assert.That(source.Sample(new SimulationStep(1200, .02f, 1004)).AbilityPressed, Is.True);
        }

        [TestCase("banco-host", false)]
        [TestCase("banco-cliente", false)]
        [TestCase("banco-host-solo", true)]
        [TestCase("banco-cliente-tardio", true)]
        [TestCase("banco-host-desconexion", true)]
        [TestCase("banco-cliente-observador", true)]
        [TestCase("banco-host-pendientes", true)]
        public void OnlyLegacyScriptsWaitForPeerAndAnArmedClockSurvivesDeparture(string script, bool solo)
        {
            var source = new MagnetismQaSequence(script);
            Assert.That(source.CanArm(1), Is.EqualTo(solo));
            Assert.That(source.CanArm(2), Is.True);
            source.Armed = true;
            Assert.That(source.CanArm(1), Is.True);
        }

        [TestCase(.02f)]
        [TestCase(1f / 60)]
        public void HostPreparesBothSignsAloneAndWaitsForLateClientBeforeCleanup(float dt)
        {
            var source = new MagnetismQaSequence("banco-host-solo") { Armed = true, Approach = Vector2.up };
            int shots = 0, removes = 0, resets = 0;
            for (ulong tick = 0; tick * dt < 65; ++tick)
            {
                double time = tick * (double)dt;
                source.PeerPresent = time >= 30;
                var step = new SimulationStep(tick, dt, 100 + time);
                var frame = source.Sample(step);
                Assert.That(source.Sample(step), Is.EqualTo(frame));
                if (frame.AbilityPressed)
                {
                    ++shots;
                    Assert.That(source.Time, Is.LessThan(11));
                    Assert.That(source.PeerPresent, Is.False);
                    Assert.That(frame.MagneticPolarity, Is.EqualTo(shots == 1 ? MagneticPolarity.Negative : MagneticPolarity.Positive));
                    Assert.That(frame.Yaw, Is.EqualTo(shots == 1 ? -40.601f : 23.629f));
                }
                if (source.Time < 48) Assert.That(frame.MagnetismRemovePressed || frame.MagnetismResetPressed, Is.False);
                if (frame.MagnetismRemovePressed) { ++removes; Assert.That(source.SincePeerJoined, Is.GreaterThanOrEqualTo(18)); }
                if (frame.MagnetismResetPressed) { ++resets; Assert.That(source.SincePeerJoined, Is.GreaterThanOrEqualTo(22)); }
            }
            Assert.That(shots, Is.EqualTo(2)); Assert.That(removes, Is.EqualTo(1)); Assert.That(resets, Is.EqualTo(1));
        }

        [Test]
        public void HostNeverCleansUpUntilAPeerHasActuallyJoinedAndLeft()
        {
            var source = new MagnetismQaSequence("banco-host-desconexion") { Armed = true };
            for (ulong tick = 0; tick <= 100; ++tick)
            {
                source.PeerPresent = tick >= 50 && tick < 70;
                var frame = source.Sample(new SimulationStep(tick, 1, tick));
                Assert.That(frame.MagnetismRemovePressed, Is.EqualTo(tick == 76));
                Assert.That(frame.MagnetismResetPressed, Is.EqualTo(tick == 80));
            }
            Assert.That(source.PeerJoinedAt, Is.EqualTo(50)); Assert.That(source.PeerLeftAt, Is.EqualTo(70));
        }

        [Test]
        public void LateClientMovesThenRemovesPositiveThroughNormalInputOnlyOnce()
        {
            var source = new MagnetismQaSequence("banco-cliente-tardio") { Armed = true, Approach = Vector2.up };
            // Sin añadir una referencia Fusion al asmdef de EditMode, como MagnetismInputTests.
            Type mapperType = Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
            object mapper = Activator.CreateInstance(mapperType);
            var map = mapperType.GetMethod("MapScripted");
            int removes = 0;
            for (ulong tick = 0; tick < 600; ++tick)
            {
                var step = new SimulationStep(tick, .02f, 1000 + tick * .02);
                var frame = source.Sample(step);
                object input = map.Invoke(mapper, new object[] { frame, true, tick, 0 });
                Assert.That(frame.AbilityPressed || frame.MagnetismResetPressed || frame.JumpPressed || frame.RetryHeld, Is.False);
                Assert.That(frame.Move, Is.EqualTo(source.Time < 3 ? Vector2.up : Vector2.zero));
                if (frame.MagnetismRemovePressed)
                {
                    ++removes;
                    Assert.That(RemoveButton(input), Is.True);
                    Assert.That(frame.MagneticPolarity, Is.EqualTo(MagneticPolarity.Positive));
                    Assert.That(frame.Yaw, Is.EqualTo(10.620f)); Assert.That(frame.Pitch, Is.EqualTo(5.962f));
                }
                Assert.That(RemoveButton(input), Is.EqualTo(frame.MagnetismRemovePressed));
                Assert.That(map.Invoke(mapper, new object[] { source.Sample(step), true, tick, 0 }), Is.EqualTo(input));
            }
            Assert.That(removes, Is.EqualTo(1));
        }
        private static bool RemoveButton(object value)
        {
            object buttons = value.GetType().GetField("Buttons").GetValue(value);
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { 8 });
        }

        [Test]
        public void ObserverNeverMutatesAndPendingScriptResetsBeforeLateJoin()
        {
            var observer = new MagnetismQaSequence("banco-cliente-observador") { Armed = true };
            var host = new MagnetismQaSequence("banco-host-pendientes") { Armed = true };
            int shots = 0, resets = 0;
            for (ulong tick = 0; tick < 60; ++tick)
            {
                var step = new SimulationStep(tick, 1, tick);
                var passive = observer.Sample(step);
                Assert.That(passive.AbilityPressed || passive.MagnetismRemovePressed || passive.MagnetismResetPressed, Is.False);
                host.PeerPresent = tick >= 25;
                var frame = host.Sample(step);
                if (frame.AbilityPressed) { ++shots; Assert.That(frame.MagneticPolarity, Is.EqualTo(MagneticPolarity.Negative)); }
                if (frame.MagnetismResetPressed) { ++resets; Assert.That(host.Time, Is.EqualTo(16)); Assert.That(host.PeerPresent, Is.False); }
            }
            Assert.That(shots, Is.EqualTo(1)); Assert.That(resets, Is.EqualTo(1));
        }

        [TestCase("0")]
        [TestCase("-1")]
        [TestCase("NaN")]
        [TestCase("Infinity")]
        [TestCase("3601")]
        [TestCase("1,5")]
        [TestCase("-fracture-report")]
        public void InvalidQuitTimesFailClosed(string seconds)
        {
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-cliente-observador",
                "-fracture-automag-quit", seconds }, out var options, out var error), Is.False);
            Assert.That(options, Is.Null); Assert.That(error, Is.Not.Null);
        }

        [Test]
        public void SessionOptionsRequireExclusiveValidRoleAndExplicitQaScript()
        {
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag-quit", "12" }, out _, out _), Is.False);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-host-solo", "-fracture-automag-quit", "12" }, out _, out _), Is.False);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-cliente-tardio", "-fracture-automag-new-session", "12" }, out _, out _), Is.False);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-host-pendientes" }, out _, out _), Is.False);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-cliente-observador", "-fracture-automag-quit", "12", "-fracture-automag-new-session", "20" }, out _, out _), Is.False);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-cliente-observador", "-fracture-automag" }, out _, out _), Is.False);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-report" }, out var absent, out var noError), Is.False);
            Assert.That(absent, Is.Null); Assert.That(noError, Is.Null);
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-cliente-observador", "-fracture-automag-quit", "12.5" }, out var quit, out _), Is.True);
            Assert.That(quit.QuitAfter, Is.EqualTo(12.5));
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", "banco-host-solo", "-fracture-automag-new-session", "18", "-fracture-automag-prepare" }, out var cycle, out _), Is.True);
            Assert.That(cycle.NewSessionAfter, Is.EqualTo(18)); Assert.That(cycle.Prepare, Is.True);
        }

        [TestCase("banco-cliente-observador", "-fracture-automag-quit", false)]
        [TestCase("banco-host-solo", "-fracture-automag-new-session", true)]
        public void SessionTimerStartsAtArmingAndEmitsOnceOutsideTheInputPoll(string script, string option, bool restart)
        {
            Assert.That(MagnetismQaOptions.TryParse(new[] { "-fracture-automag", script, option, "12.5" }, out var options, out _), Is.True);
            var source = new MagnetismQaSequence(script);
            source.Sample(new SimulationStep(0, .02f, 100));
            Assert.That(source.TakeSessionAction(options, out _), Is.False);
            source.Armed = true;
            source.Sample(new SimulationStep(1, .02f, 200));
            Assert.That(source.TakeSessionAction(options, out _), Is.False);
            source.Sample(new SimulationStep(2, .02f, 212.49));
            Assert.That(source.TakeSessionAction(options, out _), Is.False);
            source.Sample(new SimulationStep(3, .02f, 212.5));
            Assert.That(source.TakeSessionAction(options, out bool newSession), Is.True);
            Assert.That(newSession, Is.EqualTo(restart));
            Assert.That(source.TakeSessionAction(options, out _), Is.False);
            source.Sample(new SimulationStep(4, .02f, 999));
            Assert.That(source.TakeSessionAction(options, out _), Is.False);
        }
    }
}
