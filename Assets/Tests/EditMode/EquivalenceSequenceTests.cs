using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceSequenceTests
    {
        private static SimulationStep Step(double time) => new SimulationStep((ulong)Math.Round(time * 50), .02f, time);

        [TestCase(1), TestCase(21), TestCase(53)]
        public void TeleportPollCannotReleaseBOrAdvanceTheObservedWait(int batch)
        {
            const float dt = 1f / 64;
            var sequence = new EquivalenceInputSequence("T3");
            sequence.ResumeAt(47.5);
            var waiting = new SimulationStep(4204, dt, 4204 * (double)dt);
            Assert.That(sequence.ObserveSentinelWindow(waiting, false, 21), Is.EqualTo("waiting"));
            for (ulong tick = 4384; tick < 4384UL + (ulong)batch; ++tick)
            {
                var input = sequence.SampleProjected(new SimulationStep(tick, dt, tick * (double)dt));
                Assert.That(input.InteractHeld, Is.False, "La emisión no resuelve la ventana ni visita B.");
                Assert.That(sequence.Time, Is.EqualTo(47.5));
                Assert.That(sequence.WaitElapsed, Is.Zero, "El reloj futuro no pertenece al mundo observado.");
            }
            var ready = new SimulationStep(4384, dt, 4384 * (double)dt);
            Assert.That(sequence.ObserveSentinelWindow(ready, true, 21), Is.EqualTo("ready"));
            Assert.That(sequence.WaitElapsed, Is.EqualTo(2.8125));
            ulong next = 4384UL + (ulong)batch;
            Assert.That(sequence.SampleProjected(new SimulationStep(next, dt, next * (double)dt)).InteractHeld, Is.True);
            Assert.That(sequence.Time, Is.EqualTo(47.5));
            Assert.That(sequence.WaitElapsed, Is.EqualTo(2.8125));
        }

        [Test]
        public void TeleportPollAcrossUnpreparedC4DoesNotConsumeItsShotOrCreateAGate()
        {
            var sequence = new EquivalenceInputSequence("T4");
            sequence.ResumeAt(23.98); sequence.Clock(Step(0));
            // El lote se recoge antes de BeforeStep: todavía no se conoce la ventana de C4.
            for (int i = 1; i <= 30; ++i)
                Assert.That(sequence.SampleProjected(Step(i * .02)).AbilityPressed, Is.False);
            Assert.That(sequence.Time, Is.EqualTo(23.98));
            Assert.That(sequence.Index, Is.EqualTo(5));
            Assert.That(sequence.ObserveSentinelWindow(Step(.02), false), Is.EqualTo("waiting"));
            Assert.That(sequence.ObserveSentinelWindow(Step(.04), true), Is.EqualTo("ready"));
            var shot = sequence.SampleProjected(Step(.62));
            Assert.That(shot.AbilityPressed, Is.True, "El umbral bloqueado sigue pendiente tras la preparación.");
            Assert.That(shot.AbilitySequence, Is.EqualTo(1));
            Assert.That(sequence.SampleProjected(Step(.62)), Is.EqualTo(shot));
            Assert.That(sequence.SampleProjected(Step(.64)).AbilityPressed, Is.False);
        }

        [TestCase(1699UL, 1737UL, 1701UL)]
        [TestCase(1750UL, 1801UL, 1734UL)]
        [TestCase(1745UL, 1798UL, 1759UL)]
        public void ProjectedTeleportKeepsFix9lShotTickWithoutChangingWorldClock(ulong frozen, ulong end, ulong placed)
        {
            var sequence = new EquivalenceInputSequence("T4"); sequence.ResumeAt(16);
            const float dt = 1f / 64;
            var ready = new SimulationStep(placed - 1, dt, (placed - 1) * (double)dt);
            sequence.ObserveSentinelWindow(ready, false); sequence.ObserveSentinelWindow(ready, true);
            int shots = 0;
            for (ulong tick = Math.Min(frozen, placed - 1); tick <= end + 3; ++tick)
            {
                var frame = sequence.SampleProjected(new SimulationStep(tick, dt, tick * (double)dt));
                Assert.That(sequence.Time, Is.EqualTo(16));
                if (!frame.AbilityPressed) continue;
                ++shots; Assert.That(tick, Is.EqualTo(placed + 19));
            }
            Assert.That(shots, Is.EqualTo(1));
        }

        [Test]
        public void ProjectionRestoresClockEvenWhenPreparationThrowsAndRestartClearsWait()
        {
            var sequence = new EquivalenceInputSequence("T4"); sequence.ResumeAt(24);
            sequence.ObserveSentinelWindow(Step(0), false);
            Assert.Throws<InvalidOperationException>(() =>
            {
                using (sequence.ProjectClock(Step(10))) throw new InvalidOperationException();
            });
            Assert.That(sequence.Time, Is.EqualTo(24)); Assert.That(sequence.WaitElapsed, Is.Zero);
            sequence.ResumeAt(0); sequence.Clock(Step(100));
            Assert.That(sequence.Time, Is.Zero); Assert.That(sequence.StageBlocked, Is.False);
        }

        [Test]
        public void PatrolWaitHoldsActionsButNotElapsedTimeAndReleaseProducesOneNormalShot()
        {
            var sequence = new EquivalenceInputSequence("T1");
            sequence.Clock(Step(0)); sequence.Clock(Step(12));
            Assert.That(sequence.Legs[sequence.Index].Name, Is.EqualTo("C2_impacto"));
            Assert.That(sequence.ObserveSentinelWindow(Step(12), false), Is.EqualTo("waiting"));
            Assert.That(sequence.Sample(Step(20)).AbilityPressed, Is.False);
            Assert.That(sequence.Time, Is.EqualTo(12).Within(1e-7));
            Assert.That(sequence.ElapsedTime, Is.EqualTo(20).Within(1e-7));
            Assert.That(sequence.ObserveSentinelWindow(Step(25), true), Is.EqualTo("ready"));
            Assert.That(sequence.ObserveSentinelWindow(Step(25), false), Is.Null);
            Assert.That(sequence.Sample(Step(25.28)).AbilityPressed, Is.False);
            var shot = sequence.Sample(Step(25.3));
            Assert.That(shot.AbilityPressed, Is.True); Assert.That(shot.AbilitySequence, Is.EqualTo(1));
            Assert.That(sequence.Sample(Step(25.3)), Is.EqualTo(shot));
            Assert.That(sequence.Sample(Step(25.32)).AbilityPressed, Is.False);
        }

        [Test]
        public void WaitDeadlineFailsEvenIfConditionArrivesAtDeadlineAndSuppressesRemainingStage()
        {
            var sequence = new EquivalenceInputSequence("T1");
            sequence.Clock(Step(0)); sequence.Clock(Step(12));
            sequence.ObserveSentinelWindow(Step(12), false);
            Assert.That(sequence.ObserveSentinelWindow(Step(28), true), Is.EqualTo("timeout"));
            Assert.That(sequence.ObserveSentinelWindow(Step(28.1), true), Is.Null);
            Assert.That(sequence.Sample(Step(28.3)).AbilityPressed, Is.False);
            sequence.Clock(Step(30));
            Assert.That(sequence.Legs[sequence.Index].Name, Is.EqualTo("rodeo_Z2"));
            Assert.That(sequence.StageBlocked, Is.False);
            sequence.Sample(Step(67));
            Assert.That(sequence.Finished, Is.True);
            Assert.That(sequence.ElapsedTime, Is.EqualTo(67).Within(1e-7));
        }

        [Test]
        public void RestartPreservesElapsedWaitAndClearsTheGate()
        {
            var sequence = new EquivalenceInputSequence("T1");
            sequence.Clock(Step(0)); sequence.Clock(Step(12));
            sequence.ObserveSentinelWindow(Step(12), false);
            sequence.ObserveSentinelWindow(Step(15), true);
            sequence.ResumeAfterRestart();
            sequence.Clock(Step(0));
            Assert.That(sequence.StageBlocked, Is.False);
            Assert.That(sequence.ElapsedTime, Is.EqualTo(sequence.Time + 3).Within(1e-7));
        }

        [Test]
        public void ConsecutiveWaitsAccumulateAndBUsesItsOwnTwentyOneSecondLimit()
        {
            var sequence = new EquivalenceInputSequence("T1");
            sequence.Clock(Step(0)); sequence.Clock(Step(12));
            sequence.ObserveSentinelWindow(Step(12), false);
            sequence.ObserveSentinelWindow(Step(15), true);
            sequence.Clock(Step(28));
            Assert.That(sequence.Legs[sequence.Index].Name, Is.EqualTo("B"));
            Assert.That(sequence.ObserveSentinelWindow(Step(28), false, 21), Is.EqualTo("waiting"));
            Assert.That(sequence.ObserveSentinelWindow(Step(44), false, 21), Is.Null);
            Assert.That(sequence.Sample(Step(44)).InteractHeld, Is.False);
            Assert.That(sequence.ObserveSentinelWindow(Step(48), true, 21), Is.EqualTo("ready"));
            Assert.That(sequence.Time, Is.EqualTo(25).Within(1e-7));
            Assert.That(sequence.ElapsedTime, Is.EqualTo(48).Within(1e-7));
            Assert.That(sequence.Sample(Step(48.02)).InteractHeld, Is.True);
        }

        [Test]
        public void CaptureStartsOutsideBothCapsulesAndWithinOneChaseTickOfTheCatchReach()
        {
            // F5-fix8: con S1 en cualquier punto de la ventana, la colocación no solapa cápsulas
            // (S1 0,45 + jugador de red 0,5 + piel 0,08) y la captura no depende de la despenetración.
            Assert.That(System.Array.Exists(EquivalenceSequence.Plan("T5"),
                leg => leg.Name == "captura" && leg.Feet == EquivalenceSequence.CaptureFeet), Is.True);
            foreach (float x in new[] { -.15f, 0f, .15f })
                foreach (float z in new[] { 28f, 28.15f })
                {
                    var window = new Vector3(x, .083f, z);
                    Assert.That(EquivalenceSequence.SentinelWindow("captura", window, Vector3.back, SentinelState.Patrol), Is.True);
                    Vector3 gap = window - EquivalenceSequence.CaptureFeet; gap.y = 0;
                    Assert.That(gap.magnitude, Is.GreaterThan(.45f + .5f + .08f));
                    Assert.That(gap.magnitude, Is.LessThan(1.25f), "a lo sumo un tick de persecución fuera del alcance de 1,2 m");
                }
        }

        [Test]
        public void SentinelWindowRequiresTheObservedReturnLegAndState()
        {
            var position = new Vector3(0, .083f, 28.06f);
            foreach (string stage in new[] { "C2_impacto", "captura" })
            {
                Assert.That(EquivalenceSequence.NeedsSentinelWindow(stage), Is.True);
                Assert.That(EquivalenceSequence.SentinelWindow(stage, position, Vector3.back, SentinelState.Patrol), Is.True);
                Assert.That(EquivalenceSequence.SentinelWindow(stage, position, Vector3.forward, SentinelState.Patrol), Is.False);
                Assert.That(EquivalenceSequence.SentinelWindow(stage, position, Vector3.back, SentinelState.Chase), Is.False);
                Assert.That(EquivalenceSequence.SentinelWindow(stage, new Vector3(4, 0, 32), Vector3.back, SentinelState.Patrol), Is.False);
            }
            Assert.That(EquivalenceSequence.SentinelWindow("S_gravedad", new Vector3(0, 0, 30), Vector3.back, SentinelState.Patrol), Is.True);
            Assert.That(EquivalenceSequence.SentinelWindow("S_gravedad", position, Vector3.back, SentinelState.Patrol), Is.False);
            Assert.That(EquivalenceSequence.SentinelWindow("S_empuje_vacio", position, Vector3.back, SentinelState.Manipulated), Is.False);
            Assert.That(EquivalenceSequence.SentinelWindow("S_empuje_vacio", new Vector3(0, .3f, 29.25f), Vector3.back, SentinelState.Manipulated), Is.True);
            Assert.That(EquivalenceSequence.SentinelWindow("S_empuje_vacio", position, Vector3.back, SentinelState.Neutralized), Is.False);
        }

        [TestCase("T1"), TestCase("T2"), TestCase("T3"), TestCase("T4"), TestCase("T5"), TestCase("T10"), TestCase("T12a"), TestCase("T12c")]
        public void QuietObserverBudgetCoversEveryPatrolWaitOfPartner(string scenario)
        {
            int s1 = EquivalenceSequence.Plan(scenario).Count(l => EquivalenceSequence.NeedsSentinelWindow(l.Name)
                && (l.Name != "C2_impacto" || l.Fire));
            int s2 = EquivalenceSequence.Plan(scenario).Count(l => l.Target == "B" || EquivalenceSequence.NeedsEvasionWindow(l.Name));
            double z1 = EquivalenceSequence.Plan(scenario).Count(l => EquivalenceSequence.NeedsZ1Window(scenario, l.Name))
                * EquivalenceSequence.Z1WaitLimit;
            Assert.That(EquivalenceSequence.WaitBudget(scenario), Is.EqualTo(s1 * EquivalenceSequence.SentinelWaitLimit + s2 * 21 + z1));
        }

        [TestCase("T1"), TestCase("T12a")]
        public void FirstBoxWaitBlocksFuturePollsAndReleasesExactlyOneOriginalShot(string scenario)
        {
            var sequence = new EquivalenceInputSequence(scenario);
            sequence.Clock(Step(0));
            Assert.That(sequence.SampleProjected(Step(2.3)).AbilityPressed, Is.False,
                "Un poll adelantado no puede disparar antes de observar S3.");
            Assert.That(sequence.ObserveSentinelWindow(Step(0), false, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("waiting"));
            Assert.That(sequence.SampleProjected(Step(20)).AbilityPressed, Is.False);
            Assert.That(sequence.ObserveSentinelWindow(Step(20), true, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("ready"));
            Assert.That(sequence.Time, Is.Zero);
            Assert.That(sequence.SampleProjected(Step(22.2)).AbilityPressed, Is.True);
            Assert.That(sequence.SampleProjected(Step(22.22)).AbilityPressed, Is.False);
            // La segunda espera protege el rodeo, incluso tras sincronizar el primer tiro.
            sequence.Clock(Step(23));
            using (sequence.ProjectClock(Step(23))) Assert.That(sequence.StageBlocked, Is.True);
            sequence.ResumeAt(0); sequence.Clock(Step(100));
            Assert.That(sequence.SampleProjected(Step(102.3)).AbilityPressed, Is.False, "R rearma también C1.");
        }

        [Test]
        public void C12RecordedFirstBoxHasContactWithOfflineS3Only()
        {
            // Geometría exacta de c12 T1_tp t=2,65999895; no integra PhysX ni mueve IA.
            var box = new Vector3(-.0009107962f, .6922021508f, 14.04735565f);
            var rotation = new Quaternion(.5898897648f, -.0407035649f, .0376550481f, .8055776954f);
            foreach (bool offline in new[] { true, false })
            {
                var s3 = offline ? new Vector3(-.8605489731f, .0833339691f, 13.6f)
                    : new Vector3(-4.95f, .0833339691f, 15);
                bool contact = EquivalenceShotGeometry.PredictContact(box, rotation, Vector3.one * .5f,
                    Vector3.zero, Vector3.zero, s3 + Vector3.up * .45f, s3 + Vector3.up * 1.45f,
                    .45f, Vector3.zero, 0, .02f, .02f, out _, out _);
                Assert.That(contact, Is.EqualTo(offline));
            }
        }

        [Test]
        public void FirstBoxWindowRejectsTheC12OfflinePhaseAndEveryOtherDirectionOrState()
        {
            var valid = new Vector3(-2.65f, .083334f, 13.6f);
            Assert.That(EquivalenceSequence.FirstBoxWindow(valid, Vector3.right, Vector3.right * 2.5f, SentinelState.Patrol), Is.True);
            // c12 al comenzar C1: Offline x=-5,z=13.6; Host en el regreso norte.
            foreach (var p in new[] { new Vector3(-5, .083334f, 13.6f), new Vector3(-5, .083334f, 15),
                new Vector3(-2.81f, .083334f, 13.6f), new Vector3(-2.49f, .083334f, 13.6f),
                new Vector3(-2.65f, .083334f, 15), new Vector3(float.NaN, 0, 13.6f) })
                Assert.That(EquivalenceSequence.FirstBoxWindow(p, Vector3.right, Vector3.right * 2.5f, SentinelState.Patrol), Is.False);
            foreach (var state in new[] { SentinelState.Chase, SentinelState.Search, SentinelState.Manipulated, SentinelState.Neutralized })
                Assert.That(EquivalenceSequence.FirstBoxWindow(valid, Vector3.right, Vector3.right * 2.5f, state), Is.False);
            foreach (var v in new[] { Vector3.zero, Vector3.left, Vector3.forward, new Vector3(float.NaN, 0, 0) })
            {
                Assert.That(EquivalenceSequence.FirstBoxWindow(valid, Vector3.right, v, SentinelState.Patrol), Is.False);
                Assert.That(EquivalenceSequence.FirstBoxWindow(valid, v, Vector3.right, SentinelState.Patrol), Is.False);
            }
        }

        [TestCase("T1"), TestCase("T12a")]
        public void Z1WaitFreezesOnlyScriptClockAndPreservesTheFollowingImpactShot(string scenario)
        {
            var sequence = new EquivalenceInputSequence(scenario);
            sequence.ResumeAt(3);
            Assert.That(sequence.ObserveSentinelWindow(Step(0), false, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("waiting"));
            var waiting = sequence.SampleProjected(Step(20));
            Assert.That(sequence.Time, Is.EqualTo(3));
            Assert.That(sequence.WaitElapsed, Is.Zero, "El poll futuro no abre ni consume la espera observada.");
            Assert.That(waiting.Move, Is.EqualTo(Vector2.zero));
            Assert.That(waiting.AbilityPressed || waiting.InteractHeld || waiting.JumpPressed || waiting.RetryHeld, Is.False);
            Assert.That(sequence.ObserveSentinelWindow(Step(20), true, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("ready"));
            Assert.That(sequence.ElapsedTime, Is.EqualTo(23));
            sequence.Clock(Step(29));
            Assert.That(sequence.Legs[sequence.Index].Name, Is.EqualTo("C2_impacto"));
            sequence.ObserveSentinelWindow(Step(29), false);
            sequence.ObserveSentinelWindow(Step(30), true);
            Assert.That(sequence.SampleProjected(Step(30.3)).AbilityPressed, Is.True);
            Assert.That(sequence.SampleProjected(Step(30.32)).AbilityPressed, Is.False);
            Assert.That(sequence.Failure, Is.Null);
        }

        [TestCase(1), TestCase(21), TestCase(53)]
        public void ProjectedTeleportCannotRunPastTheUnobservedZ1Gate(int batch)
        {
            var sequence = new EquivalenceInputSequence("T1");
            sequence.ResumeAt(2.98); sequence.Clock(Step(0));
            for (int tick = 1; tick <= batch; ++tick)
            {
                using (sequence.ProjectClock(Step(tick * .02)))
                    Assert.That(sequence.StageBlocked, Is.True);
                sequence.SampleProjected(Step(tick * .02));
            }
            Assert.That(sequence.Index, Is.Zero);
            Assert.That(sequence.WaitElapsed, Is.Zero);
            Assert.That(sequence.ObserveSentinelWindow(Step(.02), false, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("waiting"));
            Assert.That(sequence.ObserveSentinelWindow(Step(.04), true, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("ready"));
            Assert.That(sequence.StageBlocked, Is.False);
            sequence.ResumeAt(3); sequence.Clock(Step(100));
            using (sequence.ProjectClock(Step(100))) Assert.That(sequence.StageBlocked, Is.True, "R rearma la ventana.");
        }

        [Test]
        public void Z1GateIsLimitedToTeleportT1AndT12aAndDoesNotChangeTheirPlans()
        {
            foreach (string scenario in EquivalenceSequence.Cases)
            {
                Assert.That(EquivalenceSequence.NeedsZ1Window(scenario, "rodeo_Z1"),
                    Is.EqualTo(scenario == "T1" || scenario == "T12a"));
                Assert.That(EquivalenceSequence.NeedsZ1Window(scenario, "C1"),
                    Is.EqualTo(scenario == "T1" || scenario == "T12a"));
            }
            var continuous = new EquivalenceInputSequence("T1", continuous: true);
            continuous.ResumeAt(3); continuous.Clock(Step(0));
            using (continuous.ProjectClock(Step(0))) Assert.That(continuous.StageBlocked, Is.False);
            Assert.That(EquivalenceSequence.NeedsZ1Window("T1", "C1"), Is.True);
            Assert.That(EquivalenceSequence.Duration("T1"), Is.EqualTo(51));
            Assert.That(EquivalenceSequence.Duration("T12a"), Is.EqualTo(60));
        }

        [TestCase(0), TestCase(3)]
        public void Z1DeadlineDoesNotOpenEvenIfThePatrolWindowArrivesOnItsLastTick(int logical)
        {
            var sequence = new EquivalenceInputSequence("T1"); sequence.ResumeAt(logical);
            sequence.ObserveSentinelWindow(Step(0), false, EquivalenceSequence.Z1WaitLimit);
            Assert.That(sequence.ObserveSentinelWindow(Step(32), true, EquivalenceSequence.Z1WaitLimit), Is.EqualTo("timeout"));
            Assert.That(sequence.StageBlocked, Is.True);
            var input = sequence.SampleProjected(Step(32.2));
            Assert.That(input.AbilityPressed || input.InteractHeld || input.JumpPressed || input.RetryHeld, Is.False);
            Assert.That(sequence.ObserveSentinelWindow(Step(32.2), true, EquivalenceSequence.Z1WaitLimit), Is.Null);
        }

        [TestCase(SentinelState.Chase), TestCase(SentinelState.Search), TestCase(SentinelState.Manipulated)]
        public void Z1WindowRejectsAnotherStateAndAllowsOnlyObservedNeutralization(SentinelState state)
        {
            var p = new Vector3(-4.7f, .083334f, 13.6f);
            Assert.That(EquivalenceSequence.Z1Window(p, Vector3.right, Vector3.right * 2.5f, state), Is.False);
            Assert.That(EquivalenceSequence.Z1Window(p, Vector3.zero, Vector3.zero, SentinelState.Neutralized), Is.True);
        }

        [Test]
        public void Z1WindowRejectsC11HostNorthRowReturnStoppedCornerAndInvalidObservations()
        {
            var valid = new Vector3(-4.7f, .083334f, 13.6f);
            Assert.That(EquivalenceSequence.Z1Window(valid, Vector3.right, Vector3.right * 2.5f, SentinelState.Patrol), Is.True);
            foreach (var p in new[] { new Vector3(1.450224f, .083334f, 15), new Vector3(-5, .083334f, 14.994207f),
                new Vector3(-5, .083334f, 13.6f), new Vector3(-4.49f, .083334f, 13.6f), new Vector3(-4.7f, 1, 13.6f),
                new Vector3(-4.7f, .083334f, 13.66f), new Vector3(float.NaN, 0, 13.6f) })
                Assert.That(EquivalenceSequence.Z1Window(p, Vector3.right, Vector3.right * 2.5f, SentinelState.Patrol), Is.False);
            foreach (var v in new[] { Vector3.zero, Vector3.left * 2.5f, Vector3.forward, new Vector3(1, float.NaN, 0) })
            {
                Assert.That(EquivalenceSequence.Z1Window(valid, Vector3.right, v, SentinelState.Patrol), Is.False);
                Assert.That(EquivalenceSequence.Z1Window(valid, v, Vector3.right * 2.5f, SentinelState.Patrol), Is.False);
            }
        }

        [TestCase(.02f, false), TestCase(1f / 64, false), TestCase(.02f, true), TestCase(1f / 64, true)]
        public void EveryNominalS3PhaseOpensWithinBudgetAndKeepsThePreparedActionClear(float dt, bool firstBox)
        {
            var points = new[] { new Vector3(-5, .083334f, 13.6f), new Vector3(5, .083334f, 13.6f),
                new Vector3(5, .083334f, 15), new Vector3(-5, .083334f, 15) };
            const float speed = 2.5f, wait = 1;
            double cycle = 4 * wait;
            for (int edge = 0; edge < points.Length; ++edge)
                cycle += Vector3.Distance(points[edge], points[(edge + 1) % points.Length]) / speed;
            void Observe(double time, out Vector3 position, out Vector3 forward, out Vector3 velocity)
            {
                double phase = time % cycle;
                position = forward = velocity = Vector3.zero;
                for (int edge = 0; edge < points.Length; ++edge)
                {
                    Vector3 delta = points[(edge + 1) % points.Length] - points[edge];
                    double travel = delta.magnitude / speed;
                    if (phase < travel + wait)
                    {
                        forward = delta.normalized;
                        velocity = phase < travel ? forward * speed : Vector3.zero;
                        position = points[edge] + forward * (float)(Math.Min(phase, travel) * speed);
                        return;
                    }
                    phase -= travel + wait;
                }
            }
            foreach (string scenario in new[] { "T1", "T12a" })
                for (double initial = 0; initial < cycle; initial += .1)
                {
                    var sequence = new EquivalenceInputSequence(scenario); sequence.ResumeAt(firstBox ? 0 : 3);
                    bool opened = false;
                    for (int tick = 0; tick * dt < EquivalenceSequence.Z1WaitLimit; ++tick)
                    {
                        double elapsed = tick * (double)dt;
                        Observe(initial + elapsed, out var p, out var f, out var v);
                        string transition = sequence.ObserveSentinelWindow(new SimulationStep((ulong)tick, dt, elapsed),
                            firstBox ? EquivalenceSequence.FirstBoxWindow(p, f, v, SentinelState.Patrol)
                                : EquivalenceSequence.Z1Window(p, f, v, SentinelState.Patrol), EquivalenceSequence.Z1WaitLimit);
                        if (transition != "ready") continue;
                        opened = true;
                        Assert.That(sequence.Time, Is.EqualTo(firstBox ? 0 : 3).Within(1e-6));
                        if (firstBox)
                        {
                            // Desde el tiro a 2,2 s hasta 2,3 s después, S3 queda lateralmente
                            // fuera del barrido de un cubo de 1 m, incluso volcado (+ radio 0,45).
                            for (double flight = 2.2; flight <= 4.5; flight += dt)
                            {
                                Observe(initial + elapsed + flight, out p, out _, out _);
                                Assert.That(Mathf.Abs(p.x), Is.GreaterThan(1.5f));
                            }
                            break;
                        }
                        // Barrido cinemático conservador sin paredes; no acredita PhysX/NavMesh.
                        for (double exposure = 0; exposure <= 5.25; exposure += dt)
                        {
                            Observe(initial + elapsed + exposure, out p, out f, out _);
                            Assert.That(EquivalenceSequence.OutsideDetection(p, f, new Vector3(-8.5f, 0, 16), 12, 110, 2.5f), Is.True);
                        }
                        break;
                    }
                    Assert.That(opened, Is.True, "Fase inicial=" + initial);
                }
        }

        [Test]
        public void CatalogIsUniqueAndEveryPlanHasFinitePositiveLegsAndTerminates()
        {
            Assert.That(EquivalenceSequence.Cases.Distinct().Count(), Is.EqualTo(EquivalenceSequence.Cases.Length));
            foreach (string id in EquivalenceSequence.Cases)
            {
                var plan = EquivalenceSequence.Plan(id);
                Assert.That(plan, Is.Not.Empty);
                foreach (var leg in plan)
                {
                    Assert.That(leg.Seconds, Is.InRange(.1, 120));
                    Assert.That(float.IsFinite(leg.Feet.x + leg.Feet.y + leg.Feet.z), Is.True);
                }
                Assert.That(EquivalenceSequence.Duration(id), Is.InRange(1, 120));
                var sequence = new EquivalenceInputSequence(id);
                sequence.Sample(new SimulationStep(0, .02f, 100));
                var end = sequence.Sample(new SimulationStep(10000, .02f, 100 + EquivalenceSequence.Duration(id) + 1));
                Assert.That(sequence.Finished, Is.True, id);
                Assert.That(end.RetryHeld || end.InteractHeld || end.AbilityPressed || end.JumpPressed, Is.False, id);
                Assert.That(end.Move, Is.EqualTo(Vector2.zero));
            }
        }

        [TestCase(.02f), TestCase(1f / 60f)]
        public void PlanIsDeterministicAndDuplicatePollDoesNotDuplicateEdges(float dt)
        {
            foreach (string id in EquivalenceSequence.Cases)
            {
                var a = new EquivalenceInputSequence(id);
                var b = new EquivalenceInputSequence(id);
                int shots = 0, jumps = 0;
                for (ulong tick = 0; tick * dt < EquivalenceSequence.Duration(id) + .5; ++tick)
                {
                    var step = new SimulationStep(tick, dt, 50 + tick * (double)dt);
                    var input = a.Sample(step);
                    Assert.That(a.Sample(step), Is.EqualTo(input), id);
                    Assert.That(b.Sample(step), Is.EqualTo(input), id);
                    if (input.AbilityPressed) ++shots;
                    if (input.JumpPressed) ++jumps;
                }
                Assert.That(shots, Is.EqualTo(a.Legs.Where(l => l.Fire).Sum(l => l.Pulses)), id);
                Assert.That(jumps, Is.EqualTo(a.Legs.Count(l => l.Jump)), id);
            }
        }

        [Test]
        public void CorrectedCrossedDoesNotFireTwiceAtFloatingBoundary()
        {
            Assert.That(EquivalenceSequence.Crossed(.38, .39999999999999, .4), Is.True);
            Assert.That(EquivalenceSequence.Crossed(.39999999999999, .42, .4), Is.False);
        }

        [Test]
        public void RetryWindowsProduceShortNoneIntermediateCheckpointLongRestart()
        {
            var input = new EquivalenceInputSequence("T6");
            var retry = new RetryHold(1.5f, 4);
            var actions = new System.Collections.Generic.List<RetryAction>();
            for (ulong tick = 0; tick * .02 < EquivalenceSequence.Duration("T6"); ++tick)
            {
                var step = new SimulationStep(tick, .02f, tick * .02);
                var action = retry.Advance(input.Sample(step).RetryHeld, step, false);
                if (action != RetryAction.None) actions.Add(action);
            }
            Assert.That(actions, Is.EqualTo(new[] { RetryAction.Checkpoint, RetryAction.RestartMission }));
        }

        [Test]
        public void EvasionWaitsCoverReturnToAAndExitWithoutFiring()
        {
            var plan = EquivalenceSequence.Plan("T2");
            Assert.That(plan.Any(l => l.Fire), Is.False);
            var a = plan.Single(l => l.Name == "A_despues_B");
            Assert.That(a.Feet, Is.EqualTo(new Vector3(-6, 0, 37.2f)));
            Assert.That(EquivalenceSequence.NeedsEvasionWindow(a.Name), Is.True);
            Assert.That(EquivalenceSequence.NeedsEvasionWindow(plan.Last().Name), Is.True);
            Assert.That(EquivalenceSequence.WaitBudget("T2"), Is.EqualTo(63));
            Assert.That(plan.Any(l => l.Name == "rodeo_este_norte"), Is.True);
            Assert.That(plan.Single(l => l.Name == "refugio_antes_A").Feet, Is.EqualTo(new Vector3(-10.5f, 1, 40.5f)));
            Assert.That(EquivalenceSequence.Duration("T2"), Is.EqualTo(59));
        }

        [Test]
        public void RecoveryShotsUseTheEastBankAndExplicitRefugesForAllFiveBoxes()
        {
            var plan = EquivalenceSequence.Plan("T4");
            Assert.That(plan.Count(l => l.Name.StartsWith("refugio_", StringComparison.Ordinal)), Is.EqualTo(5));
            foreach (var shot in plan.Where(l => l.Fire))
            {
                Assert.That(shot.Feet, Is.EqualTo(shot.Ability == AbilityKind.Gravity ? new Vector3(11, 0, 30) : new Vector3(11.4f, 0, 30)));
                // Suelo_Z2_Este: x=10..12, z=18..38. Cápsula Fusion de radio .5.
                Assert.That(shot.Feet.x - .5f, Is.GreaterThan(10));
                Assert.That(shot.Feet.x + .5f, Is.LessThan(12));
                Assert.That(shot.Feet.z, Is.InRange(18.5f, 37.5f));
                Assert.That(shot.FireAt, Is.EqualTo(.3));
                Assert.That(EquivalenceSequence.NeedsSentinelWindow(shot.Name), Is.True);
                Assert.That(EquivalenceSequence.SentinelWindow(shot.Name, new Vector3(4, 0, 30), Vector3.forward, SentinelState.Patrol), Is.True);
                Assert.That(EquivalenceSequence.SentinelWindow(shot.Name, new Vector3(4, 0, 30), Vector3.forward, SentinelState.Chase), Is.False);
                Assert.That(EquivalenceSequence.SentinelWindow(shot.Name, new Vector3(11, 0, 30), Vector3.forward, SentinelState.Patrol), Is.False);
            }
            Assert.That(plan.Count(l => l.Ability == AbilityKind.Gravity), Is.EqualTo(2));
            Assert.That(EquivalenceSequence.Duration("T4"), Is.EqualTo(43));
            Assert.That(EquivalenceSequence.WaitBudget("T4"), Is.EqualTo(112));
        }

        private static bool Impact(Vector3 position, Vector3 forward, SentinelState state = SentinelState.Patrol,
            Vector3? box = null, Vector3? feet = null, Vector3? refuge = null, float lead = .3f, float speed = 8)
            => EquivalenceSequence.ImpactGeometry(position, forward, state, box ?? EquivalenceSequence.ImpactBoxCenter,
                feet ?? EquivalenceSequence.ImpactFiringFeet, refuge ?? EquivalenceSequence.ImpactRefuge,
                12, 110, 2.5f, 2.5f, lead, .9f, speed);

        [TestCase(28f), TestCase(28.12f), TestCase(28.15f)]
        public void ImpactReleasePredictsTheCrateCorridorAndKeepsRefugeOutsideVision(float z)
        {
            var position = new Vector3(0, .08f, z);
            Assert.That(Impact(position, Vector3.back), Is.True);
            Assert.That(EquivalenceSequence.OutsideDetection(position, Vector3.back, new Vector3(-1.5f, 0, 23), 12, 110, 2.5f), Is.False,
                "La pose de fix6 seguía dentro del cono después del flanco.");
            for (float t = 0; t < .8f; t += .015625f)
                foreach (Vector3 feet in new[] { EquivalenceSequence.ImpactRefuge, EquivalenceSequence.ImpactFiringFeet })
                    Assert.That(EquivalenceSequence.OutsideDetection(position + Vector3.back * (2.5f * t), Vector3.back,
                        feet, 12, 110, 2.5f), Is.True);
            Assert.That(Impact(position + Vector3.back * .75f, Vector3.back, lead: 0), Is.True,
                "La geometría se revalida en el tick real del disparo, sin exigir otra vez la franja de liberación.");
        }

        [Test]
        public void ImpactRejectsMatchingPatrolBandWithWrongCrateOperatorSectorOrRefuge()
        {
            var position = new Vector3(0, .08f, 28.12f);
            Assert.That(Impact(position, Vector3.back, box: new Vector3(2, .5f, 24)), Is.False);
            Assert.That(Impact(position, Vector3.back, box: new Vector3(-.25f, .5f, 24), feet: new Vector3(-1.5f, 0, 23)), Is.False,
                "La pose natural nueva tampoco sustituye el montaje lateral de -Teleport.");
            Assert.That(Impact(position, Vector3.back, feet: new Vector3(-1.5f, 0, 23)), Is.False);
            Assert.That(Impact(position, Vector3.back, refuge: new Vector3(-1.5f, 0, 23)), Is.False);
            Assert.That(Impact(position, Vector3.forward), Is.False);
            Assert.That(Impact(new Vector3(4, .08f, 28.12f), Vector3.back), Is.False);
            Assert.That(Impact(position, Vector3.back, SentinelState.Chase), Is.False);
            Assert.That(Impact(position, Vector3.back, SentinelState.Search), Is.False);
            Assert.That(Impact(position, Vector3.back, SentinelState.Neutralized), Is.False);
            Assert.That(Impact(position, Vector3.back, lead: float.NaN), Is.False);
            Assert.That(Impact(position, Vector3.back, speed: 0), Is.False);
            Assert.That(Impact(position, Vector3.back, speed: float.NaN), Is.False);
            Assert.That(Impact(position, Vector3.back, speed: 2), Is.False,
                "Estar cerca del rayo al disparar no basta si S1 habrá salido al llegar la caja.");
        }

        [TestCase(28f), TestCase(28.12f), TestCase(28.15f)]
        public void LateralCrateSweepInterceptsPatrolWithoutChaseAtBothSimulationRates(float z)
        {
            foreach (float dt in new[] { .02f, 1f / 64 })
                foreach (float speed in new[] { 4f, 6f, 8f })
                {
                    bool intersects = false;
                    for (float t = 0; t <= .5f; t += dt)
                    {
                        Vector3 crate = EquivalenceSequence.ImpactBoxCenter + Vector3.right * (speed * t);
                        Vector3 sentinel = new Vector3(0, 0, z - 2.5f * (.3f + t));
                        // Caja de semiextensión .5 y cápsula de radio .4: distancia al punto
                        // más cercano del rectángulo, sin confundir sus esquinas con un círculo.
                        float dx = Math.Max(0, Math.Abs(crate.x - sentinel.x) - .5f);
                        float dz = Math.Max(0, Math.Abs(crate.z - sentinel.z) - .5f);
                        if (dx * dx + dz * dz <= .4f * .4f)
                            intersects = true;
                    }
                    Assert.That(intersects, Is.True, "Intersección del barrido horizontal a " + dt + " s y " + speed + " m/s");
                }
        }

        [Test]
        public void GravityAlternativeWaitsInRefugeInsteadOfVisitingAnUnusedImpactShot()
        {
            var leg = EquivalenceSequence.Plan("T3").Single(l => l.Name == "C2_impacto");
            Assert.That(leg.Fire, Is.False);
            Assert.That(leg.Feet, Is.EqualTo(EquivalenceSequence.ImpactRefuge));
            Assert.That(leg.Seconds, Is.EqualTo(2));
            foreach (string scenario in new[] { "T1", "T12a" })
            {
                var shot = EquivalenceSequence.Plan(scenario).Single(l => l.Name == "C2_impacto");
                Assert.That(shot.Fire, Is.True);
                Assert.That(shot.Feet, Is.EqualTo(EquivalenceSequence.ImpactFiringFeet));
                Assert.That(shot.FireAt, Is.EqualTo(.3));
                Assert.That(shot.Pulses, Is.EqualTo(1));
            }
        }

        [Test]
        public void DetectionGeometryUsesRangeConeAndProximityWithoutAssumingOcclusion()
        {
            Assert.That(EquivalenceSequence.OutsideDetection(Vector3.zero, Vector3.forward, new Vector3(0, 0, 13), 12, 110, 2.5f), Is.True);
            Assert.That(EquivalenceSequence.OutsideDetection(Vector3.zero, Vector3.forward, new Vector3(0, 0, 8), 12, 110, 2.5f), Is.False);
            Assert.That(EquivalenceSequence.OutsideDetection(Vector3.zero, Vector3.forward, new Vector3(-8, 0, 0), 12, 110, 2.5f), Is.True);
            Assert.That(EquivalenceSequence.OutsideDetection(Vector3.zero, Vector3.forward, new Vector3(-2, 0, 0), 12, 110, 2.5f), Is.False);
        }

        [Test]
        public void ImpactRefugeIsOutsideDetectionAlongTheWholeNominalS1Patrol()
        {
            var corners = new[] { new Vector3(0, 0, 26), new Vector3(4, 0, 26),
                new Vector3(4, 0, 32), new Vector3(0, 0, 32) };
            for (int leg = 0; leg < corners.Length; ++leg)
            {
                Vector3 start = corners[leg], end = corners[(leg + 1) % corners.Length];
                for (int sample = 0; sample <= 100; ++sample)
                    Assert.That(EquivalenceSequence.OutsideDetection(Vector3.Lerp(start, end, sample / 100f),
                        (end - start).normalized, EquivalenceSequence.ImpactRefuge, 12, 110, 2.5f), Is.True);
            }
        }

        [TestCase(28.5f), TestCase(29.25f), TestCase(30.5f)]
        public void SentinelShotLineCrossesPitCenterInsteadOfContinuingSouth(float z)
        {
            var sentinel = new Vector3(0, .3f, z);
            Vector3 feet = EquivalenceSequence.PitFiringFeet(sentinel);
            Vector3 direction = sentinel - feet; direction.y = 0;
            Vector3 atPit = sentinel + direction * ((8 - sentinel.x) / direction.x);
            Assert.That(atPit.z, Is.EqualTo(30).Within(.001));
            Assert.That(feet.x, Is.LessThan(sentinel.x));
            Assert.That(feet.y, Is.Zero);
        }

        [Test]
        public void LoadGravityCanExpireBeforeFinalSixtySecondBoundaryAndEachFallHasSafeRefuge()
        {
            var load = EquivalenceSequence.Plan("T12b");
            double begin = 0, lastGravity = 0;
            foreach (var leg in load)
            {
                if (leg.Ability == AbilityKind.Gravity) lastGravity = begin + leg.FireAt;
                begin += leg.Seconds;
            }
            // Duración normal de 5 s: el guion anterior terminaba con el décimo efecto activo.
            Assert.That(lastGravity + 5, Is.LessThan(60));
            var cycles = EquivalenceSequence.Plan("T12c");
            Assert.That(cycles.Count(l => l.Fire), Is.EqualTo(4));
            Assert.That(cycles.Where(l => l.Fire).All(l => l.Feet.x > 10 && l.FireAt < .6), Is.True);
            Assert.That(cycles.Count(l => l.Name.StartsWith("refugio_", StringComparison.Ordinal)), Is.EqualTo(4));
            Assert.That(cycles.Where(l => l.Name.StartsWith("caida_", StringComparison.Ordinal)).Count(), Is.EqualTo(4));
            Assert.That(cycles.Any(l => l.Retry), Is.False);
        }

        [Test]
        public void SmallBoxesRestoreNaturallyBeforePushWhileSentinelAndHeavyBoxesKeepCombination()
        {
            var plan = EquivalenceSequence.Plan("T3");
            foreach (string box in new[] { "C1", "C3", "C4", "C5", "S1" })
            {
                double begin = 0, gravityAt = -1, pushAt = -1;
                foreach (var leg in plan)
                {
                    if (leg.Target == box && leg.Fire)
                    {
                        if (leg.Ability == AbilityKind.Gravity) gravityAt = begin + leg.FireAt;
                        else if (pushAt < 0) pushAt = begin + leg.FireAt;
                    }
                    begin += leg.Seconds;
                }
                Assert.That(gravityAt, Is.GreaterThanOrEqualTo(0));
                Assert.That(pushAt - gravityAt, box == "C1" || box == "C3"
                    ? Is.GreaterThan(6.5) : Is.LessThan(5));
            }
            Assert.That(EquivalenceSequence.Duration("T3"), Is.EqualTo(73.5));
        }

        [Test]
        public void CheckpointRouteLeavesAAfterActivationWithoutExtendingTheScenario()
        {
            var plan = EquivalenceSequence.Plan("T5");
            int a = Array.FindIndex(plan, l => l.Name == "A");
            Assert.That(plan[a].Seconds, Is.EqualTo(1.25));
            Assert.That(plan[a + 1].Name, Is.EqualTo("refugio_A"));
            Assert.That(plan[a + 1].Feet, Is.EqualTo(new Vector3(-2, 0, 3)));
            Assert.That(plan.TakeWhile(l => l.Name != "CP1").Sum(l => l.Seconds), Is.EqualTo(15));
            Assert.That(EquivalenceSequence.Duration("T5"), Is.EqualTo(36));
        }

        [Test]
        public void ReloadChangesEpochAndSkipsRemainingRetryHold()
        {
            var source = new EquivalenceInputSequence("T6");
            source.Sample(new SimulationStep(0, .02f, 0));
            source.Sample(new SimulationStep(650, .02f, 13));
            Assert.That(source.Legs[source.Index].Retry, Is.True);
            source.ResumeAfterRestart();
            var input = source.Sample(new SimulationStep(0, .02f, 0));
            Assert.That(source.Time, Is.GreaterThan(13.3));
            Assert.That(input.RetryHeld || input.AbilityPressed || input.JumpPressed, Is.False);
        }

        [TestCase("T12a"), TestCase("T12b"), TestCase("T12c")]
        public void EachLoadWindowIsSixtySeconds(string id)
            => Assert.That(EquivalenceSequence.Duration(id), Is.EqualTo(60).Within(1e-6));

        [Test]
        public void QuietPartnerHasIndependentClockAndNoActions()
        {
            var quiet = new EquivalenceInputSequence("Quieto", 61);
            for (ulong i = 0; i <= 3100; ++i)
            {
                var frame = quiet.Sample(new SimulationStep(i, .02f, 200 + i * .02));
                Assert.That(frame.Move == Vector2.zero && !frame.AbilityPressed && !frame.InteractHeld && !frame.RetryHeld, Is.True);
            }
            Assert.That(quiet.Finished, Is.True);
        }
    }
}
