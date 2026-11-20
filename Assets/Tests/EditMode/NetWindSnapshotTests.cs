using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class NetWindSnapshotTests
    {
        private static Type Net(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static WindSettings Settings(float acceleration = 8, float cooldown = 4, string binding = "<Keyboard>/5")
            => new WindSettings(10, 80, acceleration, 3, cooldown, 16, 6, 1, 2, binding);
        private static object Current(ulong epoch = 2, ulong start = 100, ulong end = 250, uint bodyId = 50)
        {
            var type = Net("NetWindCurrent");
            var id = Activator.CreateInstance(type.GetField("Body").FieldType);
            id.GetType().GetField("Raw").SetValue(id, bodyId);
            return type.GetMethod("From").Invoke(null, new[] { (object)new WindCurrentSnapshot(1, epoch, 2, 3, 4,
                Vector3.forward, start, end), id });
        }
        [Test]
        public void SnapshotPreservesEffectWorldBodyAndCatalogIdentitiesAndFixedDirection()
        {
            object current = Current(); var type = current.GetType();
            Assert.That(type.GetField("Effect").GetValue(current), Is.EqualTo(1UL));
            Assert.That(type.GetField("Epoch").GetValue(current), Is.EqualTo(2UL));
            Assert.That(type.GetField("CatalogId").GetValue(current), Is.EqualTo(3));
            Assert.That(type.GetField("BodyEpoch").GetValue(current), Is.EqualTo(4UL));
            Assert.That(type.GetField("Direction").GetValue(current), Is.EqualTo(Vector3.forward));
            object id = type.GetField("Body").GetValue(current);
            Assert.That(id.GetType().GetField("Raw").GetValue(id), Is.EqualTo(50U));
        }
        [TestCase(99UL, 0)] [TestCase(100UL, 3)] [TestCase(200UL, 1)] [TestCase(250UL, 0)] [TestCase(300UL, 0)]
        public void LateSnapshotShowsOnlyRemainingIntervalWithoutStartingANewSimulation(ulong tick, double seconds)
        {
            object current = Current();
            double remaining = (double)current.GetType().GetMethod("RemainingSeconds")
                .Invoke(current, new object[] { 2UL, tick, .02f });
            Assert.That(remaining, Is.EqualTo(seconds).Within(.000001));
        }
        [Test]
        public void WrongWorldEpochOrMissingPhysicalIdentityCannotPresentAnActiveCurrent()
        {
            foreach (var current in new[] { Current(), Current(bodyId: 0) })
                Assert.That(current.GetType().GetMethod("IsCurrent").Invoke(current, new object[] { 3UL, 200UL }), Is.False);
            object missing = Current(bodyId: 0);
            Assert.That(missing.GetType().GetMethod("IsCurrent").Invoke(missing, new object[] { 2UL, 200UL }), Is.False);
        }
        [Test]
        public void ConfigurationRequiresBothSchemaAndBalanceIncludingBindingToMatch()
        {
            var type = Net("NetWindConfiguration"); object configuration = type.GetMethod("From").Invoke(null, new object[] { Settings() });
            var match = type.GetMethod("Matches");
            Assert.That(match.Invoke(configuration, new object[] { Settings() }), Is.True);
            foreach (var changed in new[] { Settings(acceleration: 9), Settings(cooldown: 5), Settings(binding: "<Keyboard>/6") })
                Assert.That(match.Invoke(configuration, new object[] { changed }), Is.False);
            type.GetField("Revision").SetValue(configuration, 99U);
            Assert.That(match.Invoke(configuration, new object[] { Settings() }), Is.False);
        }
        [Test]
        public void ResultCursorSuppressesHistoryOnLateJoinAndResetButEmitsANewLiveResultOnce()
        {
            object cursor = Activator.CreateInstance(Net("NetWindResultCursor")); var method = cursor.GetType().GetMethod("Observe");
            Assert.That(method.Invoke(cursor, new object[] { 2UL, 2UL, 7U }), Is.False);
            Assert.That(method.Invoke(cursor, new object[] { 2UL, 2UL, 7U }), Is.False);
            Assert.That(method.Invoke(cursor, new object[] { 2UL, 2UL, 8U }), Is.True);
            Assert.That(method.Invoke(cursor, new object[] { 2UL, 2UL, 8U }), Is.False);
            Assert.That(method.Invoke(cursor, new object[] { 3UL, 2UL, 8U }), Is.False);
            Assert.That(method.Invoke(cursor, new object[] { 3UL, 2UL, 9U }), Is.False);
            Assert.That(method.Invoke(cursor, new object[] { 3UL, 3UL, 10U }), Is.True);
        }
        [Test]
        public void SnapshotCooldownFeedsTheSameHudModelWithoutAnHistoricalAcceptedMessage()
        {
            var presentation = new WindPresentation { Available = true, Selected = AbilityKind.Wind,
                State = new WindPlayerSnapshot(2, 2, 200, 300, .02f, 4, 2, 2) };
            Assert.That(presentation.Text, Does.Contain("2.0 s").And.Contain("2/2").And.Not.Contain("iniciada"));
            presentation.State = new WindPlayerSnapshot(2, 2, 300, 300, .02f, 4, 0, 2);
            Assert.That(presentation.Text, Does.Contain("Listo"));
        }
        [Test]
        public void DisconnectAndNewLifeKeepBothAcceptedSlotsUntilExpiryThenResetClearsCooldown()
        {
            var rules = new WindRules(Settings(), 2); var results = new List<WindResolution>(); var motions = new List<WindMotion>();
            foreach (int player in new[] { 1, 2, 3 }) rules.SetPlayerGeneration(player, 1);
            var bodies = new[] { new WindBodySample(1, 1, Vector3.zero, 25) };
            var a = new WindCommand(1, 1, 2, 1, 1, 1, Vector3.right);
            var b = new WindCommand(2, 1, 2, 1, 1, 1, Vector3.left);
            rules.Step(100, .02f, new[] { b, a }, bodies, results, motions);
            rules.SetPlayerGeneration(2, 2);
            rules.Step(101, .02f, new[] { new WindCommand(3, 1, 2, 1, 1, 1, Vector3.forward) }, bodies, results, motions);
            Assert.That(results[0].Reason, Is.EqualTo(WindReason.TeamLimit)); Assert.That(rules.Currents.Length, Is.EqualTo(2));
            Assert.That(rules.PlayerState(2).ReadyTick, Is.EqualTo(300));
            Assert.That(motions[0].Acceleration, Is.EqualTo(Vector3.zero));
            rules.Reset(3); Assert.That(rules.Currents, Is.Empty); Assert.That(rules.PlayerState(2).ReadyTick, Is.Zero);
        }
        [Test]
        public void WindClosesInAfterTickBeforeTheUnchangedMagneticWorldAndHasBoundedTransport()
        {
            var wind = Net("NetWindWorld"); var magnetic = Net("NetMagnetismWorld");
            Assert.That(Array.Exists(wind.GetInterfaces(), t => t.Name == "IAfterTick"), Is.True);
            int windOrder = wind.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;
            int magneticOrder = magnetic.GetCustomAttribute<DefaultExecutionOrder>()?.order ?? 0;
            Assert.That(windOrder, Is.LessThan(magneticOrder));
            Assert.That(wind.GetField("MaxCurrents").GetRawConstantValue(), Is.EqualTo(2));
            Assert.That(wind.GetField("MaxPlayers").GetRawConstantValue(), Is.EqualTo(2));
        }
    }
}
