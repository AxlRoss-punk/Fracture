using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionDataTests
    {
        private MissionData _mission;
        private InteractionData _interaction;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        [SetUp]
        public void SetUp()
        {
            _mission = ScriptableObject.CreateInstance<MissionData>();
            _interaction = ScriptableObject.CreateInstance<InteractionData>();
        }
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_mission);
            Object.DestroyImmediate(_interaction);
        }

        [Test]
        public void DefaultsMatchApprovedDesign()
        {
            Assert.That(_mission.IsValid, Is.True);
            Assert.That(_mission.HoldDuration, Is.EqualTo(1f));
            Assert.That(_mission.FirstObjective, Is.Not.EqualTo(_mission.SecondObjective));
            Assert.That(_interaction.IsValid, Is.True);
            Assert.That(_interaction.Range, Is.EqualTo(2.5f));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidDurationRemainsInvalidWithoutSilentlyClampingAsset(float value)
        {
            Set(_mission, "_holdDuration", value);
            Assert.That(_mission.IsValid, Is.False);
            Assert.That(_mission.HoldDuration, Is.EqualTo(value));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidInteractionRangeIsRejectedByDataAndService(float value)
        {
            Set(_interaction, "_range", value);
            Assert.That(_interaction.IsValid, Is.False);
            Assert.Throws<ArgumentException>(() => new InteractionService(new PlayerId(1), new World(), _interaction));
        }

        [TestCase(0UL, 2UL)]
        [TestCase(1UL, 0UL)]
        [TestCase(1UL, 1UL)]
        public void InvalidOrRepeatedObjectiveIdsInvalidateAsset(ulong first, ulong second)
        {
            Set(_mission, "_firstObjective", new ObjectiveId(first));
            Set(_mission, "_secondObjective", new ObjectiveId(second));
            Assert.That(_mission.IsValid, Is.False);
        }

        [TestCase(0f)]
        [TestCase(1f)]
        public void SessionProgressNeverMutatesEitherAsset(float duration)
        {
            Set(_mission, "_holdDuration", duration);
            string missionBefore = JsonUtility.ToJson(_mission);
            string interactionBefore = JsonUtility.ToJson(_interaction);
            var mission = new MissionObjectives(_mission.FirstObjective, _mission.SecondObjective, _mission.HoldDuration);
            var player = new PlayerId(1);
            for (ulong tick = 0; tick < 8; ++tick)
            {
                var step = new SimulationStep(tick, 0.25f, tick * 0.25d);
                mission.TryInteract(tick < 4 ? _mission.FirstObjective : _mission.SecondObjective,
                    new ValidatedInteraction(player, 1, step, true));
                mission.EndStep(step);
            }
            Assert.That(mission.Snapshot.ExitOpen, Is.True);
            var interaction = new InteractionService(player, new World(), _interaction);
            interaction.SetActive(false);
            interaction.SetActive(true);
            Assert.That(JsonUtility.ToJson(_mission), Is.EqualTo(missionBefore));
            Assert.That(JsonUtility.ToJson(_interaction), Is.EqualTo(interactionBefore));
            var nextSession = new MissionObjectives(_mission.FirstObjective, _mission.SecondObjective, _mission.HoldDuration);
            Assert.That(nextSession.Snapshot.ActivatedCount, Is.Zero);
        }

        private sealed class World : IInteractionWorld
        {
            public InteractionQueryResult Query(in InteractionQuery query) => default;
        }
    }
}
