using System;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class InteractionServiceTests
    {
        private sealed class Terminal : IInteractable
        {
            private readonly MissionObjectives _mission;
            public ObjectiveId Id { get; }
            public string DisplayName => "Estabilizador Oeste";
            public int Calls;
            public Terminal(MissionObjectives mission, ulong id = 1) { _mission = mission; Id = new ObjectiveId(id); }
            public ObjectiveSnapshot GetState(PlayerId player) => _mission.GetState(Id, player);
            public InteractionResult TryInteract(in ValidatedInteraction interaction)
            {
                ++Calls;
                return _mission.TryInteract(Id, interaction);
            }
            public void CancelInteraction(PlayerId player, ulong generation) => _mission.CancelInteraction(Id, player, generation);
        }
        private sealed class World : IInteractionWorld
        {
            public InteractionQueryResult Result;
            public InteractionQuery LastQuery;
            public int Queries;
            public InteractionQueryResult Query(in InteractionQuery query)
            { ++Queries; LastQuery = query; return Result; }
        }
        private static PlayerInputFrame Input(bool held) => new PlayerInputFrame(Vector2.zero,
            0, 0, false, false, 0, interactHeld: held);
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, 0.25f, tick * 0.25d);

        [TestCase(2.5f, true)]
        [TestCase(2.5001f, false)]
        [TestCase(-1f, false)]
        [TestCase(float.NaN, false)]
        [TestCase(float.PositiveInfinity, false)]
        public void SurfaceDistanceLimitIsInclusiveAndRechecked(float distance, bool accepted)
        {
            var mission = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 0f);
            var terminal = new Terminal(mission);
            var world = new World { Result = new InteractionQueryResult(InteractionQueryReason.Valid, terminal, distance: distance) };
            var service = new InteractionService(new PlayerId(1), world, 2.5f);
            InteractionResult result = service.Simulate(Input(true), service.Generation, Vector3.up, Vector3.forward, Step(0));
            Assert.That(result.Accepted, Is.EqualTo(accepted));
            Assert.That(terminal.Calls, Is.EqualTo(accepted ? 1 : 0));
            Assert.That(world.LastQuery.Origin, Is.EqualTo(Vector3.up));
            Assert.That(world.LastQuery.Range, Is.EqualTo(2.5f));
        }

        [TestCase(InteractionQueryReason.NoTarget, InteractionReason.NoTarget)]
        [TestCase(InteractionQueryReason.Blocked, InteractionReason.Blocked)]
        [TestCase(InteractionQueryReason.OutOfRange, InteractionReason.OutOfRange)]
        public void QueryRejectionsNeverInvokeAnInteractable(InteractionQueryReason queryReason, InteractionReason reason)
        {
            var world = new World { Result = new InteractionQueryResult(queryReason) };
            var service = new InteractionService(new PlayerId(1), world, 2.5f);
            Assert.That(service.Simulate(Input(true), 1, Vector3.zero, Vector3.forward, Step(0)).Reason, Is.EqualTo(reason));
            Assert.That(service.CurrentFocus, Is.Null);
        }

        [Test]
        public void FocusPublishesOnlyOnIdentityChangeIncludingClear()
        {
            var mission = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 1f);
            var terminal = new Terminal(mission);
            var world = new World { Result = new InteractionQueryResult(InteractionQueryReason.Valid, terminal) };
            var service = new InteractionService(new PlayerId(1), world, 2.5f);
            int changes = 0;
            service.FocusChanged += _ => ++changes;
            service.Simulate(Input(false), 1, Vector3.zero, Vector3.forward, Step(0));
            service.Simulate(Input(false), 1, Vector3.zero, Vector3.forward, Step(1));
            Assert.That(terminal.Calls, Is.Zero);
            Assert.That(changes, Is.EqualTo(1));
            world.Result = default;
            service.Simulate(Input(false), 1, Vector3.zero, Vector3.forward, Step(2));
            service.Simulate(Input(false), 1, Vector3.zero, Vector3.forward, Step(3));
            Assert.That(changes, Is.EqualTo(2));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void ReleaseOcclusionRangeOrOtherFocusImmediatelyCancelsHold(int interruption)
        {
            var player = new PlayerId(1);
            var mission = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 1f);
            var terminal = new Terminal(mission);
            var world = new World { Result = new InteractionQueryResult(InteractionQueryReason.Valid, terminal) };
            var service = new InteractionService(player, world, 2.5f);
            service.Simulate(Input(true), 1, Vector3.zero, Vector3.forward, Step(0));
            Assert.That(mission.GetState(terminal.Id, player).Progress, Is.EqualTo(0.25f));
            if (interruption == 1) world.Result = new InteractionQueryResult(InteractionQueryReason.Blocked);
            if (interruption == 2) world.Result = new InteractionQueryResult(InteractionQueryReason.OutOfRange);
            if (interruption == 3) world.Result = new InteractionQueryResult(InteractionQueryReason.Valid, new Terminal(mission, 2));
            service.Simulate(Input(interruption != 0), 1, Vector3.zero, Vector3.forward, Step(1));
            Assert.That(mission.GetState(terminal.Id, player).Progress, Is.Zero);
        }

        [Test]
        public void InactiveAndOldGenerationCannotInteractAndDeactivationCancelsImmediately()
        {
            var player = new PlayerId(1);
            var mission = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 1f);
            var terminal = new Terminal(mission);
            var world = new World { Result = new InteractionQueryResult(InteractionQueryReason.Valid, terminal) };
            var service = new InteractionService(player, world, 2.5f);
            service.Simulate(Input(true), 1, Vector3.zero, Vector3.forward, Step(0));
            service.SetActive(false);
            Assert.That(mission.GetState(terminal.Id, player).Progress, Is.Zero);
            Assert.That(service.CurrentFocus, Is.Null);
            Assert.That(service.Generation, Is.EqualTo(2));
            Assert.That(service.Simulate(Input(true), service.Generation, Vector3.zero, Vector3.forward, Step(1)).Reason,
                Is.EqualTo(InteractionReason.InactivePlayer));
            service.SetActive(false);
            Assert.That(service.Generation, Is.EqualTo(2));
            service.SetActive(true);
            Assert.That(service.Simulate(Input(true), 1, Vector3.zero, Vector3.forward, Step(2)).Reason,
                Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(terminal.Calls, Is.EqualTo(1));
            service.Simulate(Input(true), service.Generation, Vector3.zero, Vector3.forward, Step(3));
            Assert.That(mission.GetState(terminal.Id, player).Progress, Is.EqualTo(0.25f));
        }

        [Test]
        public void DuplicateTickDoesNotQueryOrAdvance()
        {
            var world = new World();
            var service = new InteractionService(new PlayerId(1), world, 2.5f);
            service.Simulate(Input(false), 1, Vector3.zero, Vector3.forward, Step(0));
            Assert.That(service.Simulate(Input(true), 1, Vector3.zero, Vector3.forward, Step(0)).Reason,
                Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(world.Queries, Is.EqualTo(1));
        }

        [Test]
        public void InvalidPoseCancelsCurrentHoldWithoutCallingThePort()
        {
            var player = new PlayerId(1);
            var mission = new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), 1f);
            var terminal = new Terminal(mission);
            var world = new World { Result = new InteractionQueryResult(InteractionQueryReason.Valid, terminal) };
            var service = new InteractionService(player, world, 2.5f);
            service.Simulate(Input(true), 1, Vector3.zero, Vector3.forward, Step(0));
            Assert.That(service.Simulate(Input(true), 1, Vector3.zero, Vector3.zero, Step(1)).Reason,
                Is.EqualTo(InteractionReason.Invalid));
            Assert.That(mission.GetState(terminal.Id, player).Progress, Is.Zero);
            Assert.That(world.Queries, Is.EqualTo(1));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidRangesAreRejected(float range)
            => Assert.Throws<ArgumentException>(() => new InteractionService(new PlayerId(1), new World(), range));

        [Test]
        public void InvalidPlayerAndMissingPortAreRejected()
        {
            Assert.Throws<ArgumentException>(() => new InteractionService(default, new World(), 2.5f));
            Assert.Throws<ArgumentException>(() => new InteractionService(new PlayerId(1), null, 2.5f));
        }

        [Test]
        public void FramePreservesHeldAndExistingConstructorCallsDefaultToFalse()
        {
            Assert.That(Input(true).InteractHeld, Is.True);
            Assert.That(Input(false).InteractHeld, Is.False);
            Assert.That(new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0).InteractHeld, Is.False);
        }
    }
}
