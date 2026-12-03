using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Un único escritor durante toda la partida. Pump se llama desde Update, nunca desde simulación.</summary>
    public sealed class CampaignSaveQueue
    {
        private static readonly List<CampaignSaveQueue> Queues = new List<CampaignSaveQueue>();
        private static CampaignSaveQueue _active;
        public static ulong ReservedRevision { get; private set; }
        public static bool HasPendingWrites
        {
            get
            {
                foreach (var queue in Queues) if (queue._worker != null || queue._pending.Count != 0) return true;
                return false;
            }
        }
        private readonly CampaignSaveStore _store;
        private readonly Queue<CampaignSaveDocument> _pending = new Queue<CampaignSaveDocument>();
        private readonly Queue<CampaignSaveWriteResult> _completed = new Queue<CampaignSaveWriteResult>();
        private Task<CampaignSaveWriteResult> _worker;
        private ulong _lastQueued;
        public CampaignSaveQueue(CampaignSaveStore store) => _store = store ?? throw new ArgumentNullException(nameof(store));
        public void Enqueue(CampaignSaveDocument document)
        {
            if (document == null || document.Revision <= _lastQueued) throw new ArgumentException("E/S fuera de orden.");
            _lastQueued = document.Revision; _pending.Enqueue(document);
            ReservedRevision = Math.Max(ReservedRevision, document.Revision);
            if (!Queues.Contains(this)) Queues.Add(this);
        }
        public static void PumpAll()
        {
            if (_active != null)
            {
                _active.PumpOne();
                if (_active._worker != null) return;
                _active = null;
            }
            for (int i = 0; i < Queues.Count; ++i)
            {
                var queue = Queues[i];
                if (queue._pending.Count == 0) { Queues.RemoveAt(i--); continue; }
                _active = queue; queue.PumpOne(); return;
            }
        }
        public void Pump() => PumpAll();
        private void PumpOne()
        {
            if (_worker != null)
            {
                if (!_worker.IsCompleted) return;
                _completed.Enqueue(_worker.GetAwaiter().GetResult()); _worker = null;
            }
            if (_pending.Count == 0) return;
            var next = _pending.Dequeue();
            _worker = Task.Run(() =>
            {
                bool ok = _store.TrySave(next, out string message);
                return new CampaignSaveWriteResult(next, ok, message);
            });
        }
        public bool TryTake(out CampaignSaveWriteResult result)
        { result = _completed.Count > 0 ? _completed.Dequeue() : null; return result != null; }
    }
    public sealed class CampaignSaveWriteResult
    {
        public CampaignSaveDocument Document { get; }
        public bool Success { get; }
        public string Message { get; }
        public CampaignSaveWriteResult(CampaignSaveDocument document, bool success, string message)
        { Document = document; Success = success; Message = message; }
    }
    /// <summary>Buzón del menú para la autoridad local. Unirse nunca transporta su documento al host.</summary>
    public static class CampaignSaveLaunch
    {
        public static CampaignSaveDocument Resume { get; private set; }
        public static ulong StorageRevision { get; private set; }
        public static CampaignSaveStore Store { get; private set; }
        public static void Set(CampaignSaveStore store, ulong revision, CampaignSaveDocument resume)
        { Store = store; StorageRevision = Math.Max(revision, CampaignSaveQueue.ReservedRevision); Resume = resume; }
        public static void Clear() { Store = null; StorageRevision = 0; Resume = null; }
    }
}
