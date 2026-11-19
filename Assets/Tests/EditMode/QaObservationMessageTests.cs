using System;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class QaObservationMessageTests
    {
        [TestCase("ability_result"), TestCase("ability_used"), TestCase("neutralized"), TestCase("neutralized_cause")]
        [TestCase("downed_cause"), TestCase("recovered"), TestCase("objective_confirmed"), TestCase("victory_confirmed")]
        [TestCase("stage_wait"), TestCase("checkpoint"), TestCase("respawn_checkpoint")]
        [TestCase("stage"), TestCase("qa_clock"), TestCase("gravity_confirmed"), TestCase("downed_confirmed"), TestCase("restart_confirmed")]
        [TestCase("route_wait"), TestCase("route_window"), TestCase("route_departure")]
        public void AuthorityEventsRoundTripWithTheirOriginalSourceTick(string name)
        {
            Assert.That(QaObservationMessage.IsAuthorityEvent(name), Is.True);
            var message = new QaObservationMessage(name, "peer", "S1", "1", Vector3.zero,
                "cause=Impact;source_tick=631", QaObservationMessage.EventTick("cause=Impact;source_tick=631", 650), 1);
            Assert.That(QaObservationMessage.TryDecode(message.Encode(), out var received), Is.True);
            Assert.That(received.Name, Is.EqualTo(name));
            Assert.That(received.SourceTick, Is.EqualTo(631));
        }

        [Test]
        public void SnapshotsAreNotRelayedAndMissingEventTickUsesObservationTick()
        {
            foreach (string name in new[] { "body_pose", "neutralized_snapshot", "result_snapshot", "initial_neutralized" })
                Assert.That(QaObservationMessage.IsAuthorityEvent(name), Is.False);
            foreach (string detail in new[] { null, "", "source_tick=-1", "source_tick=invalid", "not_source_tick=2" })
                Assert.That(QaObservationMessage.EventTick(detail, 650), Is.EqualTo(650));
        }

        private static QaObservationMessage Message(string detail = "signo −; coma,\"salto\"\nñ")
            => new QaObservationMessage("ability_result", "peer", "C3", "Accepted",
                new Vector3(-12.5f, .75f, 49), detail, 1944, 203);
        [Test]
        public void RoundTripPreservesUnicodePositionAndCausalIdentity()
        {
            var original = Message();
            Assert.That(QaObservationMessage.TryDecode(original.Encode(), out var copy), Is.True);
            Assert.That(copy.Name, Is.EqualTo(original.Name)); Assert.That(copy.Actor, Is.EqualTo(original.Actor));
            Assert.That(copy.Target, Is.EqualTo(original.Target)); Assert.That(copy.Value, Is.EqualTo(original.Value));
            Assert.That(copy.Detail, Is.EqualTo(original.Detail)); Assert.That(copy.Position, Is.EqualTo(original.Position));
            Assert.That(copy.SourceTick, Is.EqualTo(1944)); Assert.That(copy.Sequence, Is.EqualTo(203));
        }
        [Test]
        public void EveryTruncatedPrefixAndTrailingBytesAreRejected()
        {
            byte[] data = Message().Encode();
            for (int length = 0; length < data.Length; ++length)
                Assert.That(QaObservationMessage.TryDecode(new ReadOnlySpan<byte>(data, 0, length), out _), Is.False, "length=" + length);
            Array.Resize(ref data, data.Length + 1);
            Assert.That(QaObservationMessage.TryDecode(data, out _), Is.False);
        }
        [TestCase(0), TestCase(4), TestCase(8), TestCase(12), TestCase(28)]
        public void UnknownHeaderNegativeIdentityOrInvalidLengthFailsClosed(int offset)
        {
            byte[] data = Message().Encode();
            Array.Copy(BitConverter.GetBytes(-1), 0, data, offset, 4);
            Assert.That(QaObservationMessage.TryDecode(data, out _), Is.False);
        }
        [Test]
        public void NonfinitePositionsAndMalformedUtf8AreRejected()
        {
            byte[] data = Message().Encode();
            Array.Copy(BitConverter.GetBytes(float.NaN), 0, data, 16, 4);
            Assert.That(QaObservationMessage.TryDecode(data, out _), Is.False);
            data = Message().Encode(); data[32] = 0xff;
            Assert.That(QaObservationMessage.TryDecode(data, out _), Is.False);
            Assert.Throws<ArgumentException>(() => new QaObservationMessage("x", "", "", "",
                new Vector3(0, float.PositiveInfinity, 0), "", 0, 1).Encode());
        }
        [Test]
        public void PayloadIsBoundedAndNullOptionalFieldsRoundTripAsEmpty()
        {
            Assert.Throws<ArgumentException>(() => Message(new string('x', QaObservationMessage.MaxBytes)).Encode());
            Assert.That(QaObservationMessage.TryDecode(new byte[QaObservationMessage.MaxBytes + 1], out _), Is.False);
            var data = new QaObservationMessage("x", null, null, null, Vector3.zero, null, 0, 1).Encode();
            Assert.That(QaObservationMessage.TryDecode(data, out var copy), Is.True);
            Assert.That(copy.Actor + copy.Target + copy.Value + copy.Detail, Is.Empty);
        }
    }
}
