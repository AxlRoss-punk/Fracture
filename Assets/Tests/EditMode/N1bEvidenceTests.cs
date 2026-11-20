using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class N1bEvidenceTests
    {
        [Test]
        public void SixtySecondsOfIdleOrOnlyInputsNeverPass()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 60; ++i) e.Consumed(i);
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
        }
        [Test]
        public void EffectsOutsideWindowCannotFillMissingTail()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 50; ++i) { e.Consumed(i); e.Effect(i, i % 2 == 0 ? "Push" : "Gravity"); }
            e.Consumed(60); e.Effect(60, "Push"); e.Effect(double.NaN, "Gravity");
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
        }
        [Test]
        public void BothAbilitiesAndEffectiveCoverageAreRequired()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i)
            {
                e.Consumed(i * 10 + 1); e.Effect(i * 10 + 1, "Push", "p" + i);
                e.Consumed(i * 10 + 4); e.Effect(i * 10 + 4, "Gravity", "g" + i);
            }
            Assert.That(e.Verdict("b", 59.9), Does.StartWith("SIN EVIDENCIA"));
            Assert.That(e.Verdict("b", 60), Is.EqualTo("PASA"));
            e.Effect(59, "Push", "p0");
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
        }
        [Test]
        public void RecoveryLoadRequiresAllFourActualEffects()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i)
            {
                e.Consumed(i * 10 + 1); e.Effect(i * 10 + 1, "Push");
                e.Effect(i * 10 + 2, "recovered"); e.Effect(i * 10 + 4, "downed");
            }
            Assert.That(e.Verdict("c", 60), Does.StartWith("FALLA"));
            for (int i = 0; i < 6; ++i) e.Effect(i * 10 + 7, "respawn");
            Assert.That(e.Verdict("c", 60), Is.EqualTo("PASA"));
        }
        [Test]
        public void RepeatedPollAndLatePollDoNotCreateExtraCommands()
        {
            var c = new N1bShotClock();
            Assert.That(c.Fire(100, 101), Is.False);
            Assert.That(c.Fire(101, 101), Is.True);
            Assert.That(c.Fire(101, 101), Is.True);
            Assert.That(c.Sequence, Is.EqualTo(1));
            Assert.That(c.Fire(102, 101), Is.False);
            Assert.That(c.Fire(110, 110), Is.True);
            Assert.That(c.Sequence, Is.EqualTo(2));
        }
        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(0)]
        [TestCase(59.999)]
        public void InvalidDurationsCannotCertifyLoad(double duration)
        {
            Assert.That(new N1bLoadEvidence().Verdict("b", duration), Does.StartWith("SIN EVIDENCIA"));
        }
        [TestCase("b", "Gravity")]
        [TestCase("c", "recovered")]
        [TestCase("c", "downed")]
        [TestCase("c", "respawn")]
        public void LargeTotalsCannotHideAMissingTypeInLastInterval(string load, string missing)
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i)
            {
                e.Consumed(i * 10 + 1);
                foreach (string kind in new[] { "Push", "Gravity", "recovered", "downed", "respawn" })
                {
                    if (i < 5 || kind != missing) e.Effect(i * 10 + 2, kind);
                    if (i == 0) for (int extra = 0; extra < 10; ++extra) e.Effect(3, kind);
                }
            }
            Assert.That(e.Verdict(load, 60), Does.StartWith("FALLA: intervalo sin efecto " + missing + " 5"));
        }
        [Test]
        public void UnknownEventsDoNotStandInForPhysicalEffects()
        {
            var e = new N1bLoadEvidence();
            for (int i = 0; i < 6; ++i) { e.Consumed(i * 10); e.Effect(i * 10, "Accepted"); }
            Assert.That(e.Verdict("b", 60), Does.StartWith("FALLA"));
            Assert.That(e.Verdict("unknown", 60), Does.StartWith("SIN EVIDENCIA"));
        }
        [Test]
        public void RepeatedCommandIsDuplicateEvenWhenReplayedInAnotherInterval()
        {
            var e = new N1bLoadEvidence();
            e.Effect(1, "Push", "actor:command=1;generation=0");
            e.Effect(51, "Push", "actor:command=1;generation=0");
            Assert.That(e.Pushes, Is.EqualTo(1));
            Assert.That(e.Duplicate, Is.True);
        }
        [Test]
        public void SameSequenceInAnotherLifeOrActorIsAnotherCommand()
        {
            var e = new N1bLoadEvidence();
            e.Effect(1, "Push", "local:command=1;generation=0");
            e.Effect(2, "Push", "peer:command=1;generation=0");
            e.Effect(3, "Push", "local:command=1;generation=1");
            Assert.That(e.Pushes, Is.EqualTo(3));
            Assert.That(e.Duplicate, Is.False);
        }
    }
}
