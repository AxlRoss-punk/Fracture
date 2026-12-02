using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>
    /// Solo transiciones autoritativas observadas localmente. La primera foto de cada fuente es una base silenciosa.
    /// El historial editorial sobrevive a R; las colas y las fotos nunca sobreviven a un cambio de época.
    /// </summary>
    public sealed class CampaignStoryPresentation
    {
        private readonly LevelId _level;
        private readonly ISet<string> _seen;
        private readonly IReadOnlyList<CampaignStoryRecord> _records;
        private readonly List<CampaignStoryRecord> _pending = new List<CampaignStoryRecord>();
        private ulong _epoch, _missionRevision, _nexusVersion;
        private bool _missionKnown, _receiverKnown, _nexusKnown;
        public ulong Epoch => _epoch;

        public CampaignStoryPresentation(LevelId level, ISet<string> history = null,
            IReadOnlyList<CampaignStoryRecord> records = null)
        { _level = level; _seen = history ?? new HashSet<string>(); _records = records ?? CampaignStoryTable.Records; }

        private bool AcceptEpoch(ulong epoch)
        {
            if (epoch == 0 || epoch < _epoch) return false;
            if (epoch != _epoch)
            {
                _epoch = epoch;
                _missionKnown = _receiverKnown = _nexusKnown = false;
                _pending.Clear();
            }
            return true;
        }

        public void ObserveMission(MissionSnapshot snapshot)
        {
            if (!AcceptEpoch(snapshot.Epoch) || (_missionKnown && snapshot.Revision < _missionRevision)) return;
            foreach (var row in _records)
            {
                if (row.Level != _level || row.Trigger != StoryTrigger.Objective) continue;
                for (int i = 0; i < snapshot.Count; ++i)
                    if (snapshot[i].Id.Value == row.Objective && snapshot[i].IsActivated)
                        Reach(row, _missionKnown);
            }
            _missionKnown = true; _missionRevision = snapshot.Revision;
        }

        public void ObserveReceiver(ulong epoch, bool active)
        {
            if (!AcceptEpoch(epoch)) return;
            if (active) Reach(StoryTrigger.Receiver, _receiverKnown);
            _receiverKnown = true;
        }

        public void ObserveNexus(NexusSnapshot snapshot)
        {
            if (!AcceptEpoch(snapshot.Epoch) || (_nexusKnown && snapshot.Version < _nexusVersion)) return;
            if (snapshot.WestSealed) Reach(StoryTrigger.WestSealed, _nexusKnown);
            if (snapshot.EastSealed) Reach(StoryTrigger.EastSealed, _nexusKnown);
            // Incluye Stopped: si la réplica salta F2, la transición sigue habiendo ocurrido.
            if (snapshot.Phase >= NexusPhase.F2) Reach(StoryTrigger.PhaseTwo, _nexusKnown);
            _nexusKnown = true; _nexusVersion = snapshot.Version;
        }

        private void Reach(StoryTrigger trigger, bool live)
        {
            foreach (var row in _records) if (row.Level == _level && row.Trigger == trigger) Reach(row, live);
        }
        private void Reach(CampaignStoryRecord row, bool live)
        {
            if (!_seen.Add(row.Id)) return;
            if (!live || string.IsNullOrEmpty(row.Text)) return;
            // Orden causal entre fuentes recibidas juntas (rejillas → refrigeración → F2 → detenido).
            int index = _pending.FindIndex(item => item.Order > row.Order);
            if (index < 0) _pending.Add(row); else _pending.Insert(index, row);
        }

        public bool TryTake(bool channelBlocked, out string text, bool combine = false)
        {
            text = string.Empty;
            if (channelBlocked || _pending.Count == 0) return false;
            // Al ganar, la cuenta atrás no espera al HUD. Presentar juntas las consecuencias aún pendientes.
            if (combine)
            {
                var batch = new System.Text.StringBuilder();
                foreach (var row in _pending)
                { if (batch.Length > 0) batch.Append('\n'); batch.Append(row.Text); }
                text = batch.ToString(); _pending.Clear(); return true;
            }
            text = _pending[0].Text; _pending.RemoveAt(0); return true;
        }
    }
}
