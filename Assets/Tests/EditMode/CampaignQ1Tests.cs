using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    /// <summary>Q1 de dominio sin Unity nativo, Photon ni archivos. No acredita la prueba de dos Players.</summary>
    public sealed class CampaignQ1Tests
    {
        private sealed class Catalog : ICampaignCatalog
        {
            public string CampaignId => "fracture";
            public bool IsValid => true;
            public int Count => 2;
            public float VictoryCountdownSeconds { get; set; }
            public RestartDuringCountdown RestartDuringCountdown => RestartDuringCountdown.RestartsLevel;
            public bool N2Enabled = true;
            public int IndexOf(LevelId id) => id == LevelId.N1 ? 0 : id == LevelId.N2 ? 1 : -1;
            public CampaignLevel GetLevel(int index) => index == 0
                ? new CampaignLevel(LevelId.N1, "N1", "Assets/N1.unity", false, true)
                : new CampaignLevel(LevelId.N2, "N2", "Assets/N2.unity", false, N2Enabled);
        }
        private sealed class Store : ICampaignProgressStore
        {
            public string Value = "";
            public int Writes;
            public string Read() => Value;
            public void Write(string value) { Value = value; ++Writes; }
            public void Save() { }
        }

        [TestCase(0f, false), TestCase(5f, false), TestCase(12.5f, false)]
        [TestCase(0f, true), TestCase(5f, true), TestCase(12.5f, true)]
        public void MissingDestinationPublishesWaitsAndRepeatsWithoutGrantingN2(float notice, bool disabled)
        {
            var catalog = new Catalog { VictoryCountdownSeconds = notice, N2Enabled = !disabled };
            var context = new CampaignLaunchContext(Guid.NewGuid(), "fracture", LevelId.N1);
            var flow = new CampaignFlow(catalog, context);
            var publications = new List<CampaignSnapshot>();
            flow.Subscribe(publications.Add);
            var stores = new[] { new Store(), new Store() };
            var progress = new[] { new CampaignProgress(catalog, stores[0]), new CampaignProgress(catalog, stores[1]) };
            foreach (var peer in progress) { Assert.That(peer.RecordArrival(context, true), Is.True); Assert.That(peer.Flush(), Is.True); }
            bool Available(CampaignLevel level) => disabled || level.Id == LevelId.N1; // tabla de build sintética
            flow.Step(new SimulationStep(1, .02f, 10), true, false, Available);
            var missing = publications[1];
            Assert.That(missing.State, Is.EqualTo(CampaignState.Unavailable));
            Assert.That(missing.Target.Id, Is.EqualTo(LevelId.N2));
            Assert.That(missing.Message, Is.EqualTo("N2 aun no disponible en esta version"));
            Assert.That(missing.CanRestart, Is.True);
            Assert.That(CampaignPresentation.Format(missing, 100), Does.Contain("N1 completado"));
            Assert.That(CampaignPresentation.Format(missing, 100), Does.Contain("R: repetir N1"));
            for (ulong tick = 2; tick <= 20; ++tick)
            {
                flow.Step(new SimulationStep(tick, .02f, 10 + tick * (notice + 1)), true, false, Available);
                Assert.That(flow.TryTakeLoadRequest(Available, out _), Is.False);
            }
            Assert.That(publications.Count, Is.EqualTo(2));
            flow.Step(new SimulationStep(21, .02f, 10 + 21 * (notice + 1)), true, true, Available);
            Assert.That(flow.TryTakeLoadRequest(Available, out CampaignLoadRequest repeat), Is.True);
            Assert.That(repeat.Target.Id, Is.EqualTo(LevelId.N1));
            Assert.That(repeat.Arrival.RunId, Is.EqualTo(context.RunId));
            Assert.That(repeat.Arrival.Epoch, Is.GreaterThan(context.Epoch));
            Assert.That(repeat.Arrival.OperationId, Is.GreaterThan(context.OperationId));
            Assert.That(repeat.Arrival.RequireRetryRelease, Is.True);
            Assert.That(flow.TryTakeLoadRequest(Available, out _), Is.False);
            var repeated = new CampaignFlow(catalog, repeat.Arrival);
            Assert.That(repeated.Snapshot.State, Is.EqualTo(CampaignState.Playing));
            foreach (var peer in progress) { Assert.That(peer.RecordArrival(repeat.Arrival, true), Is.False); Assert.That(peer.Flush(), Is.True); }
            foreach (var store in stores) { Assert.That(store.Value, Is.EqualTo("1|fracture|N1")); Assert.That(store.Writes, Is.EqualTo(1)); }
            flow.Close();
            Assert.That(flow.TryTakeLoadRequest(Available, out _), Is.False);
        }
    }
}
