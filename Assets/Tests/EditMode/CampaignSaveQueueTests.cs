using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignSaveQueueTests
    {
        private sealed class Slots : ICampaignSaveSlotStorage
        {
            private readonly Dictionary<string, byte[]> _bytes = new Dictionary<string, byte[]>();
            public int Writes, ThreadId;
            public bool Fail;
            public byte[] Read(string key) => _bytes.TryGetValue(key, out var b) ? (byte[])b.Clone() : null;
            public void WriteAtomic(string key, byte[] bytes)
            {
                ++Writes; ThreadId = Thread.CurrentThread.ManagedThreadId;
                if (Fail) throw new IOException(); _bytes[key] = (byte[])bytes.Clone();
            }
        }
        private static CampaignSaveStore Store(Slots slots) => new CampaignSaveStore(slots,
            new CampaignSaveRules(CampaignSaveTestData.Content()).Validate, true);
        private static CampaignSaveWriteResult Wait(CampaignSaveQueue queue)
        {
            var clock = Stopwatch.StartNew();
            do
            {
                CampaignSaveQueue.PumpAll(); if (queue.TryTake(out var result)) return result;
                Thread.Yield();
            } while (clock.ElapsedMilliseconds < 3000);
            Assert.Fail("El escritor no finalizó."); return null;
        }
        [Test] public void EnqueueDoesNotPerformIoAndWorkerConfirmsReadback()
        {
            var slots = new Slots(); var queue = new CampaignSaveQueue(Store(slots));
            queue.Enqueue(CampaignSaveTestData.Document()); Assert.That(slots.Writes, Is.Zero);
            var result = Wait(queue); Assert.That(result.Success, Is.True); Assert.That(result.Message, Is.EqualTo("Guardado"));
            Assert.That(slots.ThreadId, Is.Not.EqualTo(Thread.CurrentThread.ManagedThreadId));
        }
        [Test] public void StationAndLivesWritesKeepTheirOrderAndNewestCounter()
        {
            var slots = new Slots(); var store = Store(slots); var queue = new CampaignSaveQueue(store);
            queue.Enqueue(CampaignSaveTestData.Document()); queue.Enqueue(CampaignSaveTestData.Document(revision: 2, lives: 2));
            Assert.That(Wait(queue).Document.Revision, Is.EqualTo(1)); Assert.That(Wait(queue).Document.Revision, Is.EqualTo(2));
            var loaded = store.Load(); Assert.That(loaded.Document.Run.Lives, Is.EqualTo(2));
            Assert.That(loaded.Document.Station.Revision, Is.EqualTo(1));
        }
        [Test] public void SceneOwnerCanDisappearAndGlobalPumpStillDrainsItsQueueBeforeNextRun()
        {
            var slots = new Slots(); var store = Store(slots);
            var previous = new CampaignSaveQueue(store); previous.Enqueue(CampaignSaveTestData.Document());
            var next = new CampaignSaveQueue(store); next.Enqueue(CampaignSaveTestData.Document(revision: 2, lives: 1));
            Assert.That(Wait(next).Success, Is.True); Assert.That(Wait(previous).Success, Is.True);
            Assert.That(store.Load().Document.Run.Lives, Is.EqualTo(1));
        }
        [Test] public void FailedWriterDoesNotAcknowledgeAndLeavesPreviousSlot()
        {
            var slots = new Slots(); var store = Store(slots); store.TrySave(CampaignSaveTestData.Document(), out _);
            slots.Fail = true; var queue = new CampaignSaveQueue(store); queue.Enqueue(CampaignSaveTestData.Document(revision: 2));
            var result = Wait(queue); Assert.That(result.Success, Is.False); Assert.That(result.Message, Is.EqualTo("No se pudo guardar"));
            Assert.That(store.Load().Document.Revision, Is.EqualTo(1));
        }
    }
}
