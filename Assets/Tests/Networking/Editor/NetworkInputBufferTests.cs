using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Networking;
using NUnit.Framework;

namespace Fracture.Tests.Networking
{
    public sealed class NetworkInputBufferTests
    {
        private static readonly PlayerId Host = new PlayerId(1);
        private static readonly PlayerId Client = new PlayerId(2);
        private NetworkInputBuffer<int, ActionResult> _buffer;

        [SetUp]
        public void SetUp() => _buffer = CreateBuffer();

        [TestCase(0, 2), TestCase(-1, 2), TestCase(2, 0), TestCase(2, -1)]
        public void CapacitiesMustBePositive(int pending, int results)
            => Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkInputBuffer<int, ActionResult>(pending, results));

        [Test]
        public void DefaultEnvelopeAndZeroIdentifiersAreInvalid()
        {
            Assert.That(default(NetworkCommand<int>).IsValid, Is.False);
            Assert.That(Submit(default), Is.EqualTo(InputEnqueueResult.Invalid));
            Assert.That(Submit(Command(Host, 0)), Is.EqualTo(InputEnqueueResult.Invalid));
            Assert.That(Submit(Command(Host, 1, generation: 0)), Is.EqualTo(InputEnqueueResult.Invalid));
            Assert.That(Submit(Command(default, 1)), Is.EqualTo(InputEnqueueResult.Invalid));
            Assert.That(Submit(Command(Host, 1, session: 0)), Is.EqualTo(InputEnqueueResult.Invalid));
            Assert.That(Submit(Command(Host, 1, epoch: 0)), Is.EqualTo(InputEnqueueResult.Invalid));
            Assert.That(_buffer.Count, Is.Zero);
        }

        [Test]
        public void OnlyAPlayingHostCanOpenAndContextCannotBeZero()
        {
            var buffer = new NetworkInputBuffer<int, ActionResult>(2, 2);
            Assert.That(buffer.IsOpen, Is.False);
            Assert.That(buffer.Enqueue(Host, Command(Host, 1), out _), Is.EqualTo(InputEnqueueResult.SessionClosed));
            Assert.Throws<ArgumentException>(() => buffer.BeginSession(default, 1, 1));
            Assert.Throws<ArgumentException>(() => buffer.BeginSession(Session(SessionRole.Client), 1, 1));
            Assert.Throws<ArgumentException>(() => buffer.BeginSession(
                new SessionSnapshot(SessionState.Loading, SessionRole.Host, "Sala", 2), 1, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.BeginSession(Session(), 0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => buffer.BeginSession(Session(), 1, 0));
            Assert.That(buffer.TryDequeue(1, out _), Is.False);
            Assert.That(buffer.RegisterPlayer(Host, 1), Is.False);
        }

        [Test]
        public void PlayerRegistrationIsExplicitAndLimitedBySessionOccupancy()
        {
            var buffer = new NetworkInputBuffer<int, ActionResult>(2, 2);
            buffer.BeginSession(Session(count: 1), 1, 1);
            Assert.That(buffer.RegisterPlayer(default, 1), Is.False);
            Assert.That(buffer.RegisterPlayer(Host, 0), Is.False);
            Assert.That(buffer.RegisterPlayer(Host, 1), Is.True);
            Assert.That(buffer.RegisterPlayer(Host, 2), Is.False);
            Assert.That(buffer.RegisterPlayer(Client, 1), Is.False);
            buffer.UpdateSession(Session());
            Assert.That(buffer.RegisterPlayer(Client, 1), Is.True);
            Assert.That(buffer.RegisterPlayer(new PlayerId(3), 1), Is.False);
        }

        [TestCase(2UL, 1UL), TestCase(1UL, 2UL)]
        public void CommandsFromAnotherSessionOrMissionAreRejected(ulong session, ulong epoch)
        {
            Assert.That(Submit(Command(Host, 1, session: session, epoch: epoch)), Is.EqualTo(InputEnqueueResult.WrongContext));
            Assert.That(_buffer.Count, Is.Zero);
            Assert.That(Submit(Command(Host, 1)), Is.EqualTo(InputEnqueueResult.Enqueued));
        }

        [Test]
        public void AuthenticatedSenderMustMatchEvenForTheHostAndUnknownPlayersCannotSubmit()
        {
            Assert.That(_buffer.Enqueue(Client, Command(Host, 1), out _), Is.EqualTo(InputEnqueueResult.WrongPlayer));
            Assert.That(_buffer.Enqueue(default, Command(Host, 1), out _), Is.EqualTo(InputEnqueueResult.WrongPlayer));
            var stranger = new PlayerId(3);
            Assert.That(_buffer.Enqueue(stranger, Command(stranger, 1), out _), Is.EqualTo(InputEnqueueResult.UnknownPlayer));
            Assert.That(_buffer.Count, Is.Zero);
        }

        [TestCase(2UL), TestCase(ulong.MaxValue)]
        public void ClientCannotPromoteItsGeneration(ulong generation)
        {
            Assert.That(Submit(Command(Host, 1, generation: generation)), Is.EqualTo(InputEnqueueResult.WrongGeneration));
            Assert.That(Submit(Command(Host, 1)), Is.EqualTo(InputEnqueueResult.Enqueued));
        }

        [Test]
        public void QueueIsBoundedPerPlayerAndFullDoesNotReserveOrEvictASequence()
        {
            Assert.That(Submit(Command(Host, 1)), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(Submit(Command(Host, 2)), Is.EqualTo(InputEnqueueResult.Enqueued));
            var retry = Command(Host, 3, tick: 2);
            Assert.That(Submit(retry), Is.EqualTo(InputEnqueueResult.Full));
            Assert.That(Submit(Command(Client, 1)), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(Submit(Command(Client, 2)), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.Count, Is.EqualTo(4));
            Assert.That(_buffer.TryDequeue(1, out var first), Is.True);
            Assert.That(first.Id.Sequence, Is.EqualTo(1));
            Assert.That(Submit(retry), Is.EqualTo(InputEnqueueResult.Full));
            Assert.That(_buffer.Complete(first, Result(first)), Is.True);
            Assert.That(Submit(retry), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.Count, Is.EqualTo(4));
        }

        [Test]
        public void OutOfOrderArrivalIsSortedByTickPlayerAndSequenceWithoutWaitingForGaps()
        {
            var expected = new[] { Command(Client, 9, tick: 1), Command(Host, 2, tick: 2),
                Command(Host, 4, tick: 2), Command(Client, 10, tick: 2) };
            for (int i = expected.Length - 1; i >= 0; --i)
                Assert.That(Submit(expected[i]), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.TryDequeue(0, out _), Is.False);
            foreach (var command in expected)
            {
                Assert.That(_buffer.TryDequeue(command.ExecutionTick, out var next), Is.True);
                Assert.That(next.Id, Is.EqualTo(command.Id));
                Assert.That(next.ExecutionTick, Is.EqualTo(command.ExecutionTick));
                Assert.That(_buffer.Complete(next, Result(next)), Is.True);
            }
            Assert.That(_buffer.TryDequeue(2, out var absent), Is.False);
            Assert.That(absent.IsValid, Is.False);
            Assert.That(_buffer.Count, Is.Zero);
        }

        [TestCase(1UL, 3UL), TestCase(3UL, 1UL)]
        public void HostScheduleCannotInvertAPlayersSequence(ulong sequence, ulong tick)
        {
            Submit(Command(Host, 2, tick: 2));
            Assert.That(Submit(Command(Host, sequence, tick: tick)), Is.EqualTo(InputEnqueueResult.InvalidOrder));
            Assert.That(_buffer.Count, Is.EqualTo(1));
        }

        [Test]
        public void DuplicateWhileQueuedOrExecutingPreservesFirstPayloadAndDoesNotOccupyAnotherSlot()
        {
            var original = Command(Host, 1, payload: 7);
            var altered = Command(Host, 1, tick: 99, payload: 42);
            Submit(original);
            Assert.That(Submit(altered), Is.EqualTo(InputEnqueueResult.DuplicatePending));
            Assert.That(_buffer.Count, Is.EqualTo(1));
            Assert.That(_buffer.TryDequeue(1, out var next), Is.True);
            Assert.That(next.Payload, Is.EqualTo(7));
            Assert.That(next.ExecutionTick, Is.EqualTo(1));
            Assert.That(Submit(altered), Is.EqualTo(InputEnqueueResult.DuplicatePending));
            Assert.That(_buffer.TryDequeue(1, out _), Is.False);
        }

        [TestCase(ActionReason.Accepted), TestCase(ActionReason.Cooldown), TestCase(ActionReason.Downed)]
        public void AcceptedAndRejectedResultsAreReplayedWithoutAnotherExecution(ActionReason reason)
        {
            var command = Command(Host, 1);
            Submit(command);
            Assert.That(_buffer.TryDequeue(1, out var next), Is.True);
            var result = Result(next, reason);
            Assert.That(_buffer.Complete(next, result), Is.True);
            Assert.That(_buffer.Complete(next, result), Is.False);
            Assert.That(_buffer.Enqueue(Host, Command(Host, 1, payload: 99), out var cached),
                Is.EqualTo(InputEnqueueResult.DuplicateResolved));
            Assert.That(cached.Command, Is.EqualTo(result.Command));
            Assert.That(cached.Reason, Is.EqualTo(reason));
            Assert.That(cached.Target, Is.EqualTo(result.Target));
            Assert.That(cached.Tick, Is.EqualTo(result.Tick));
            Assert.That(_buffer.TryDequeue(2, out _), Is.False);
            Assert.That(_buffer.Count, Is.Zero);
        }

        [Test]
        public void ResultWindowEvictionAndSequenceGapsNeverAllowReplay()
        {
            foreach (ulong sequence in new[] { 2UL, 4UL, 6UL })
            {
                var command = Command(Host, sequence, tick: sequence);
                Assert.That(Submit(command), Is.EqualTo(InputEnqueueResult.Enqueued));
                Assert.That(_buffer.TryDequeue(sequence, out var next), Is.True);
                _buffer.Complete(next, Result(next));
            }
            Assert.That(Submit(Command(Host, 2)), Is.EqualTo(InputEnqueueResult.Obsolete));
            Assert.That(Submit(Command(Host, 3)), Is.EqualTo(InputEnqueueResult.Obsolete));
            Assert.That(Submit(Command(Host, 4)), Is.EqualTo(InputEnqueueResult.DuplicateResolved));
            Assert.That(Submit(Command(Host, 6)), Is.EqualTo(InputEnqueueResult.DuplicateResolved));
            Assert.That(_buffer.Count, Is.Zero);
        }

        [Test]
        public void SameSequenceFromTwoPlayersHasIndependentResults()
        {
            Submit(Command(Client, 1));
            Submit(Command(Host, 1));
            Assert.That(_buffer.TryDequeue(1, out var host), Is.True);
            Assert.That(host.Id.Player, Is.EqualTo(Host));
            Assert.That(_buffer.TryDequeue(1, out _), Is.False);
            _buffer.Complete(host, Result(host));
            Assert.That(_buffer.TryDequeue(1, out var client), Is.True);
            _buffer.Complete(client, Result(client, ActionReason.Blocked));
            Assert.That(_buffer.Enqueue(Host, host, out var a), Is.EqualTo(InputEnqueueResult.DuplicateResolved));
            Assert.That(_buffer.Enqueue(Client, client, out var b), Is.EqualTo(InputEnqueueResult.DuplicateResolved));
            Assert.That(a.Reason, Is.EqualTo(ActionReason.Accepted));
            Assert.That(b.Reason, Is.EqualTo(ActionReason.Blocked));
        }

        [Test]
        public void SealedTicksRejectNewLateCommandsAndClockCannotGoBackwards()
        {
            Assert.That(_buffer.TryDequeue(5, out _), Is.False);
            Assert.That(Submit(Command(Host, 1, tick: 4)), Is.EqualTo(InputEnqueueResult.Late));
            Assert.That(Submit(Command(Host, 1, tick: 5)), Is.EqualTo(InputEnqueueResult.Late));
            Assert.That(Submit(Command(Host, 1, tick: 6)), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.TryDequeue(4, out _), Is.False);
            Assert.That(_buffer.TryDequeue(5, out _), Is.False);
            Assert.That(_buffer.TryDequeue(6, out var next), Is.True);
            _buffer.Complete(next, Result(next));
        }

        [Test]
        public void WrongCompletionCannotUnblockOrPoisonTheResultCache()
        {
            var original = Command(Host, 1);
            Assert.That(_buffer.Complete(original, Result(original)), Is.False);
            Submit(original);
            _buffer.TryDequeue(1, out var next);
            var wrong = new[] { Command(Client, 1), Command(Host, 2), Command(Host, 1, generation: 2),
                Command(Host, 1, epoch: 2), Command(Host, 1, session: 2), Command(Host, 1, tick: 2) };
            foreach (var command in wrong) Assert.That(_buffer.Complete(command, Result(command)), Is.False);
            Assert.That(Submit(original), Is.EqualTo(InputEnqueueResult.DuplicatePending));
            Assert.That(_buffer.Complete(next, Result(next)), Is.True);
            Assert.That(Submit(original), Is.EqualTo(InputEnqueueResult.DuplicateResolved));
        }

        [Test]
        public void RespawnClearsOnlyThatPlayersPendingResultsAndInFlightCommand()
        {
            var first = Command(Host, 1);
            Submit(first);
            _buffer.TryDequeue(1, out var completed);
            _buffer.Complete(completed, Result(completed));
            Submit(Command(Host, 2, tick: 2));
            Submit(Command(Host, 3, tick: 3));
            Submit(Command(Client, 1, tick: 2));
            _buffer.TryDequeue(2, out var inFlight);
            Assert.That(_buffer.ResetPlayer(Host, 2), Is.True);
            Assert.That(_buffer.Count, Is.EqualTo(1));
            Assert.That(_buffer.Complete(inFlight, Result(inFlight)), Is.False);
            Assert.That(Submit(first), Is.EqualTo(InputEnqueueResult.WrongGeneration));
            Assert.That(Submit(Command(Host, 1, tick: 3, generation: 2)), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.TryDequeue(2, out var client), Is.True);
            Assert.That(client.Id.Player, Is.EqualTo(Client));
            _buffer.Complete(client, Result(client));
            Assert.That(_buffer.TryDequeue(3, out var respawned), Is.True);
            Assert.That(respawned.Id.Generation, Is.EqualTo(2));
        }

        [TestCase(0UL), TestCase(1UL)]
        public void OldGenerationUpdatesCannotClearCurrentCommands(ulong generation)
        {
            Submit(Command(Host, 1));
            Assert.That(_buffer.ResetPlayer(Host, generation), Is.False);
            Assert.That(_buffer.ResetPlayer(new PlayerId(3), 2), Is.False);
            Assert.That(_buffer.Count, Is.EqualTo(1));
        }

        [Test]
        public void ClientDepartureKeepsTheHostRunningAndFreesAPlaceForAFreshIdentity()
        {
            Submit(Command(Client, 1));
            _buffer.TryDequeue(1, out var client);
            Submit(Command(Host, 1, tick: 2));
            Assert.That(_buffer.RemovePlayer(Client), Is.True);
            Assert.That(_buffer.RemovePlayer(Client), Is.False);
            _buffer.UpdateSession(Session(count: 1));
            Assert.That(_buffer.IsOpen, Is.True);
            Assert.That(_buffer.Complete(client, Result(client)), Is.False);
            Assert.That(Submit(Command(Client, 2, tick: 2)), Is.EqualTo(InputEnqueueResult.UnknownPlayer));
            Assert.That(_buffer.TryDequeue(2, out var host), Is.True);
            Assert.That(host.Id.Player, Is.EqualTo(Host));
            _buffer.Complete(host, Result(host));
            _buffer.UpdateSession(Session());
            Assert.That(_buffer.RegisterPlayer(new PlayerId(3), 1), Is.True);
        }

        [TestCase(SessionState.Closing), TestCase(SessionState.Inactive), TestCase(SessionState.Loading)]
        public void LeavingPlayingDiscardsAllWorkAndCannotReopenFromASnapshotAlone(SessionState state)
        {
            Submit(Command(Host, 1));
            _buffer.TryDequeue(1, out var inFlight);
            Submit(Command(Client, 1, tick: 2));
            var snapshot = state == SessionState.Inactive ? default : new SessionSnapshot(state, SessionRole.Host, "Sala", 2);
            _buffer.UpdateSession(snapshot);
            Assert.That(_buffer.IsOpen, Is.False);
            Assert.That(_buffer.Count, Is.Zero);
            Assert.That(_buffer.Complete(inFlight, Result(inFlight)), Is.False);
            Assert.That(_buffer.TryDequeue(2, out _), Is.False);
            _buffer.UpdateSession(Session());
            Assert.That(_buffer.IsOpen, Is.False);
        }

        [Test]
        public void RoleOrRoomChangeAlsoClosesTheBuffer()
        {
            _buffer.UpdateSession(Session(SessionRole.Client));
            Assert.That(_buffer.IsOpen, Is.False);
            _buffer = CreateBuffer();
            _buffer.UpdateSession(new SessionSnapshot(SessionState.Playing, SessionRole.Host, "Otra", 2));
            Assert.That(_buffer.IsOpen, Is.False);
        }

        [TestCase(2UL, 1UL), TestCase(1UL, 2UL)]
        public void NewSessionOrMissionCannotReceiveOldCommandsCompletionsOrCachedResults(ulong session, ulong epoch)
        {
            var old = Command(Host, 1);
            Submit(old);
            _buffer.TryDequeue(1, out var completed);
            _buffer.Complete(completed, Result(completed));
            Submit(Command(Client, 1, tick: 2));
            _buffer.TryDequeue(2, out var inFlight);
            _buffer.BeginSession(Session(), session, epoch);
            Assert.That(_buffer.Count, Is.Zero);
            Assert.That(_buffer.RegisterPlayer(Host, 1), Is.True);
            Assert.That(_buffer.Complete(inFlight, Result(inFlight)), Is.False);
            Assert.That(Submit(old), Is.EqualTo(InputEnqueueResult.WrongContext));
            var fresh = Command(Host, 1, tick: 0, session: session, epoch: epoch);
            Assert.That(Submit(fresh), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.TryDequeue(0, out var next), Is.True);
            Assert.That(next.SessionId, Is.EqualTo(session));
            Assert.That(next.MissionEpoch, Is.EqualTo(epoch));
        }

        [Test]
        public void SequenceAndTickLimitsDoNotWrapIntoFreshCommands()
        {
            var last = Command(Host, ulong.MaxValue, tick: ulong.MaxValue);
            Assert.That(Submit(last), Is.EqualTo(InputEnqueueResult.Enqueued));
            Assert.That(_buffer.TryDequeue(ulong.MaxValue, out var next), Is.True);
            _buffer.Complete(next, Result(next));
            Assert.That(Submit(last), Is.EqualTo(InputEnqueueResult.DuplicateResolved));
            Assert.That(Submit(Command(Host, 1, tick: ulong.MaxValue)), Is.EqualTo(InputEnqueueResult.Obsolete));
            Assert.That(Submit(Command(Host, 0)), Is.EqualTo(InputEnqueueResult.Invalid));
        }

        [Test]
        public void ManyReorderedAndRepeatedCommandsExecuteOnceInTheSameOrder()
        {
            _buffer = CreateBuffer(64, 3);
            var commands = new List<NetworkCommand<int>>();
            for (ulong sequence = 1; sequence <= 32; ++sequence)
            {
                commands.Add(Command(Host, sequence, tick: sequence / 4));
                commands.Add(Command(Client, sequence, tick: sequence / 4));
            }
            // Permutación determinista: ninguna llegada conserva el orden global.
            for (int i = 0; i < commands.Count; ++i)
            {
                var command = commands[(i * 17) % commands.Count];
                Assert.That(Submit(command), Is.EqualTo(InputEnqueueResult.Enqueued));
                Assert.That(Submit(command), Is.EqualTo(InputEnqueueResult.DuplicatePending));
            }
            commands.Sort((left, right) =>
            {
                int tick = left.ExecutionTick.CompareTo(right.ExecutionTick);
                int player = left.Id.Player.Value.CompareTo(right.Id.Player.Value);
                return tick != 0 ? tick : player != 0 ? player : left.Id.Sequence.CompareTo(right.Id.Sequence);
            });
            foreach (var expected in commands)
            {
                Assert.That(_buffer.TryDequeue(8, out var actual), Is.True);
                Assert.That(actual.Id, Is.EqualTo(expected.Id));
                Assert.That(actual.ExecutionTick, Is.EqualTo(expected.ExecutionTick));
                _buffer.Complete(actual, Result(actual));
            }
            Assert.That(_buffer.TryDequeue(8, out _), Is.False);
            foreach (var command in commands)
                Assert.That(Submit(command), Is.EqualTo(command.Id.Sequence > 29
                    ? InputEnqueueResult.DuplicateResolved : InputEnqueueResult.Obsolete));
        }

        private InputEnqueueResult Submit(NetworkCommand<int> command)
            => _buffer.Enqueue(command.Id.Player, command, out _);

        private static NetworkInputBuffer<int, ActionResult> CreateBuffer(int pending = 2, int results = 2)
        {
            var buffer = new NetworkInputBuffer<int, ActionResult>(pending, results);
            buffer.BeginSession(Session(), 1, 1);
            buffer.RegisterPlayer(Host, 1);
            buffer.RegisterPlayer(Client, 1);
            return buffer;
        }

        private static SessionSnapshot Session(SessionRole role = SessionRole.Host, int count = 2)
            => new SessionSnapshot(SessionState.Playing, role, "Sala", count);

        private static NetworkCommand<int> Command(PlayerId player, ulong sequence, ulong tick = 1,
            ulong generation = 1, ulong session = 1, ulong epoch = 1, int payload = 0)
            => new NetworkCommand<int>(session, epoch, new CommandId(player, sequence, generation), tick, payload);

        private static ActionResult Result(NetworkCommand<int> command, ActionReason reason = ActionReason.Accepted)
            => new ActionResult(command.Id, reason, new EntityId(17), command.ExecutionTick);
    }
}
