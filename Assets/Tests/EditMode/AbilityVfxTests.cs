using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class AbilityVfxTests
    {
        [Test]
        public void QueueKeepsFifoAndOnlyTheTwelveNewestPositionsWithoutGrowing()
        {
            var queue = new AbilityVfxQueue();
            for (int i = 0; i < 40; ++i) queue.Enqueue(new AbilityVfxCue(AbilityKind.Push, new Vector3(i, 0, 0), i));
            Assert.That(queue.Count, Is.EqualTo(12));
            for (int i = 28; i < 40; ++i)
            {
                Assert.That(queue.TryDequeue(out var cue), Is.True);
                Assert.That(cue.Position.x, Is.EqualTo(i));
                Assert.That(cue.CreatedAt, Is.EqualTo(i));
            }
            Assert.That(queue.TryDequeue(out _), Is.False);
            queue.Enqueue(new AbilityVfxCue(AbilityKind.Wind, Vector3.zero)); queue.Clear();
            Assert.That(queue.Count, Is.Zero);
        }

        [Test]
        public void InvalidAbilityAndNonFinitePositionsCannotEnterPresentation()
        {
            var queue = new AbilityVfxQueue();
            foreach (var kind in new[] { AbilityKind.None, (AbilityKind)99 })
                Assert.That(queue.Enqueue(new AbilityVfxCue(kind, Vector3.zero)), Is.False);
            foreach (float n in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            {
                Assert.That(queue.Enqueue(new AbilityVfxCue(AbilityKind.Push, new Vector3(0, n, 0))), Is.False);
                Assert.That(queue.Enqueue(new AbilityVfxCue(AbilityKind.Push, Vector3.zero, n)), Is.False);
            }
            Assert.That(queue.Count, Is.Zero);
        }

        [Test]
        public void FourAbilitiesHaveDifferentShapesAndDesaturatedColorsAwayFromReservedSignals()
        {
            var shapes = new HashSet<AbilityVfxShape>();
            var reserved = new[] { new Color(.1f, .55f, 1f), new Color(.4f, 1.6f, 2f),
                new Color(1f, .55f, .1f), new Color(.9f, .15f, .1f), new Color(.95f, .65f, .05f) };
            foreach (var kind in new[] { AbilityKind.Push, AbilityKind.Gravity, AbilityKind.Magnetism, AbilityKind.Wind })
            {
                var cue = new AbilityVfxCue(kind, Vector3.zero); shapes.Add(cue.Shape);
                Color.RGBToHSV(cue.Color, out _, out float saturation, out _);
                Assert.That(saturation, Is.LessThan(.4f));
                foreach (var color in reserved)
                    Assert.That(Vector3.Distance(new Vector3(cue.Color.r, cue.Color.g, cue.Color.b),
                        new Vector3(color.r, color.g, color.b)), Is.GreaterThan(.3f));
            }
            Assert.That(shapes.Count, Is.EqualTo(4));
            Assert.That(AbilityVfxCue.Duration, Is.GreaterThan(0).And.LessThanOrEqualTo(.4f));
        }

        [Test]
        public void CatchingUpCannotStartAnExpiredOrFutureCue()
        {
            Assert.That(AbilityVfxCue.IsFresh(0), Is.True);
            Assert.That(AbilityVfxCue.IsFresh(AbilityVfxCue.Duration), Is.True);
            var queue = new AbilityVfxQueue();
            queue.Enqueue(new AbilityVfxCue(AbilityKind.Wind, Vector3.zero, 5));
            Assert.That(queue.TryDequeue(out var old), Is.True);
            Assert.That(AbilityVfxCue.IsFresh(6 - old.CreatedAt), Is.False, "Un atasco no rejuvenece una señal encolada.");
            foreach (double age in new[] { -.01, .4, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
                Assert.That(AbilityVfxCue.IsFresh(age), Is.False);
        }

        [Test]
        public void SnapshotCursorSuppressesLateJoinReplayOldEpochsRollbackAndRecovery()
        {
            var cursor = new AbilityVfxCursor();
            Assert.That(cursor.Observe(2, 70), Is.False);
            Assert.That(cursor.Observe(2, 71), Is.True);
            Assert.That(cursor.Observe(2, 71), Is.False);
            Assert.That(cursor.Observe(2, 69), Is.False);
            Assert.That(cursor.Observe(2, 0), Is.False);
            Assert.That(cursor.Observe(2, 71), Is.False);
            Assert.That(cursor.Observe(3, 80), Is.False);
            Assert.That(cursor.Observe(2, 900), Is.False);
            Assert.That(cursor.Observe(3, 81), Is.True);
            cursor.Reset(); Assert.That(cursor.Observe(3, 95), Is.False);
            Assert.That(cursor.Observe(3, 96), Is.True);
        }

        [Test]
        public void LiveEventCursorAcceptsFirstConfirmedEventButRejectsDuplicatesAndObsoleteCommands()
        {
            var cursor = new AbilityVfxCursor(suppressInitial: false);
            Assert.That(cursor.Observe(1, 1), Is.True);
            Assert.That(cursor.Observe(1, 1), Is.False);
            Assert.That(cursor.Observe(1, 0), Is.False);
            Assert.That(cursor.Observe(2, 1), Is.True);
            Assert.That(cursor.Observe(1, 50), Is.False);
        }

        [Test]
        public void GravityOnlyEmitsNewConfirmedIntervalsIncludingRefreshWhileActive()
        {
            var history = new AbilityVfxHistory();
            Assert.That(history.ObserveGravity(0, 20, 10), Is.False, "Gravedad ya activa al entrar.");
            Assert.That(history.ObserveGravity(0, 22, 12), Is.True);
            Assert.That(history.ObserveGravity(0, 22, 12), Is.False);
            Assert.That(history.ObserveGravity(0, 0, 13), Is.False, "Cancelar o recuperar no es usar.");
            Assert.That(history.ObserveGravity(0, 22, 13), Is.False, "No repetir un intervalo anterior.");
            Assert.That(history.ObserveGravity(0, 23, 24), Is.False, "No reproducir un intervalo ya vencido.");
            Assert.That(history.ObserveGravity(1, 0, 0), Is.False);
            Assert.That(history.ObserveGravity(0, 900, 1), Is.False);
            Assert.That(history.ObserveGravity(1, 10, 1), Is.True);
            history.Reset(); Assert.That(history.ObserveGravity(1, 20, 2), Is.False);
        }

        [Test]
        public void MagnetismSuppressesInitialChargeAttachmentExpiryAndResetWithoutEncodingPolarityInCue()
        {
            var history = new AbilityVfxHistory();
            Assert.That(history.ObserveMagnetism(0, MagneticPolarity.Positive), Is.False);
            Assert.That(history.ObserveMagnetism(0, MagneticPolarity.Positive), Is.False);
            Assert.That(history.ObserveMagnetism(0, MagneticPolarity.None), Is.False);
            Assert.That(history.ObserveMagnetism(0, MagneticPolarity.Negative), Is.True);
            Assert.That(history.ObserveMagnetism(0, MagneticPolarity.Negative), Is.False);
            Assert.That(history.ObserveMagnetism(1, MagneticPolarity.Positive), Is.False);
            Assert.That(history.ObserveMagnetism(0, MagneticPolarity.Negative), Is.False);
            Assert.That(history.ObserveMagnetism(1, MagneticPolarity.Negative), Is.True);
            Assert.That(history.ObserveMagnetism(1, MagneticPolarity.None), Is.False);
        }

    }
}
