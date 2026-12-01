using System;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    /// <summary>Ejercita el cursor de producción que usa LateUpdate, sin duplicar su lógica en la prueba.</summary>
    public sealed class NetPushAbilityVfxTests
    {
        internal sealed class Cursor
        {
            private readonly object _cursor = Activator.CreateInstance(Type.GetType(
                "Fracture.Networking.FusionAdapter.NetPushVfxCursor, Fracture.Networking.Fusion", true));
            public bool Observe(ulong restart, int ready, int now, float delta = .02f,
                float cooldown = .6f, bool valid = true)
                => (bool)_cursor.GetType().GetMethod("Observe").Invoke(_cursor,
                    new object[] { restart, ready, now, delta, cooldown, valid });
            public void Reset() => _cursor.GetType().GetMethod("Reset").Invoke(_cursor, null);
        }

        [Test]
        public void HostAndClientConsumeEachPushConfirmationOnceIncludingRepeatedPushesOnTheSameTarget()
        {
            foreach (var peer in new[] { new Cursor(), new Cursor() })
            {
                Assert.That(peer.Observe(0, 0, 100), Is.False);
                Assert.That(peer.Observe(0, 130, 100), Is.True);
                Assert.That(peer.Observe(0, 130, 101), Is.False);
                Assert.That(peer.Observe(0, 160, 130), Is.True);
                Assert.That(peer.Observe(0, 160, 130), Is.False);
                Assert.That(peer.Observe(0, 130, 131), Is.False, "Un snapshot anterior no rearma un pulso.");
            }
        }

        [Test]
        public void LateJoinReenableAndRestartCountEstablishSilentBaselines()
        {
            var cursor = new Cursor();
            Assert.That(cursor.Observe(4, 130, 100), Is.False, "Entrada tardía con un empuje fresco.");
            Assert.That(cursor.Observe(4, 160, 130), Is.True);
            cursor.Reset();
            Assert.That(cursor.Observe(4, 160, 130), Is.False, "Reenlace o reactivación.");
            Assert.That(cursor.Observe(5, 0, 140), Is.False, "Reinicio observado con tick cero.");
            Assert.That(cursor.Observe(4, 900, 141), Is.False, "Snapshot de la misión anterior.");
            Assert.That(cursor.Observe(5, 180, 150), Is.True);
            Assert.That(cursor.Observe(6, 220, 190), Is.False, "Primer snapshot tras reinicio ya contiene un uso.");
            Assert.That(cursor.Observe(6, 250, 220), Is.True);
        }

        [Test]
        public void ClearedCooldownCannotReplayThePreviousConfirmation()
        {
            var cursor = new Cursor();
            cursor.Observe(0, 0, 100);
            Assert.That(cursor.Observe(0, 130, 100), Is.True);
            Assert.That(cursor.Observe(0, 0, 101), Is.False);
            Assert.That(cursor.Observe(0, 130, 102), Is.False);
        }

        [Test]
        public void MissingTargetIsConsumedEvenIfItBecomesValidLater()
        {
            var cursor = new Cursor();
            cursor.Observe(0, 0, 100);
            Assert.That(cursor.Observe(0, 130, 100, valid: false), Is.False);
            Assert.That(cursor.Observe(0, 130, 101), Is.False);
            Assert.That(cursor.Observe(0, 160, 130), Is.True);
        }

        [Test]
        public void CooldownIsRemovedBeforeCheckingAgeAndOldOrFutureConfirmationsAreConsumed()
        {
            var cursor = new Cursor();
            cursor.Observe(0, 0, 100);
            Assert.That(cursor.Observe(0, 130, 116), Is.True, "Uso en el límite de 0,32 s.");
            Assert.That(cursor.Observe(0, 160, 147), Is.False, "Uso con 0,34 s, aunque ReadyTick siga futuro.");
            Assert.That(cursor.Observe(0, 160, 130), Is.False, "No rejuvenecerlo al retroceder el reloj.");
            Assert.That(cursor.Observe(0, 190, 159), Is.False, "No anticipar un uso del tick 160.");
            Assert.That(cursor.Observe(0, 190, 160), Is.False);
            Assert.That(cursor.Observe(0, 220, 190), Is.True);
        }

        [Test]
        public void RoundedAndZeroCooldownsUseTheExistingReadyTickWithoutNewNetworkTime()
        {
            foreach (float cooldown in new[] { 0f, .6f, 1.5f, .617f })
            {
                var cursor = new Cursor();
                float delta = 1f / 60;
                cursor.Observe(0, 0, 600, delta, cooldown);
                // Misma conversión de ReadyAt a PushReadyTick que publica NetAbilities.
                double readyAt = (double)600 * delta + cooldown;
                int readyTick = (int)Math.Round((float)(readyAt / delta));
                Assert.That(cursor.Observe(0, readyTick, 600, delta, cooldown), Is.True);
            }
        }

        [Test]
        public void InvalidTimingCannotEmitOrReplayAConfirmation()
        {
            foreach (float invalid in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, -1f })
            {
                var cursor = new Cursor(); cursor.Observe(0, 0, 100);
                Assert.That(cursor.Observe(0, 130, 100, delta: invalid), Is.False);
                Assert.That(cursor.Observe(0, 130, 100), Is.False);
                Assert.That(cursor.Observe(0, 160, 130, cooldown: invalid), Is.False);
                Assert.That(cursor.Observe(0, 160, 130), Is.False);
            }
            var zeroDelta = new Cursor(); zeroDelta.Observe(0, 0, 100);
            Assert.That(zeroDelta.Observe(0, 130, 100, delta: 0), Is.False);
        }
    }
}
