using System;
using Fracture.Contracts;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Identidad y consumo de los efectos de carga. No depende de callbacks ni objetos Unity.</summary>
    public sealed class CampaignLoadCycle
    {
        public CampaignLaunchContext Current { get; private set; }
        public CampaignLoadRequest Pending { get; private set; }
        public bool IsLoading { get; private set; }
        private bool _attempted, _dispatched, _closed;
        private ulong _worldEpochFloor;

        public CampaignLoadCycle(CampaignLaunchContext initial) { Current = initial; _worldEpochFloor = initial.Epoch; }
        public void ObserveWorldEpoch(ulong epoch) => _worldEpochFloor = Math.Max(_worldEpochFloor, epoch);
        public bool Begin(CampaignLoadRequest request)
        {
            if (_closed || IsLoading || !Current.IsValid || !request.Arrival.IsValid
                || (request.BeginsNewRun ? !request.IsStationRestore || request.Target.Id != LevelId.N1
                    || request.Arrival.RunId == Current.RunId : request.Arrival.RunId != Current.RunId)
                || request.Arrival.CampaignId != Current.CampaignId
                || (request.IsStationRestore ? request.Arrival.Epoch <= _worldEpochFloor : request.Arrival.Epoch != _worldEpochFloor + 1)
                || request.Arrival.OperationId <= Current.OperationId
                || request.Target.Id != request.Arrival.Level) return false;
            Pending = request; IsLoading = true; _attempted = _dispatched = false;
            return true;
        }
        public bool TryDispatch(Func<CampaignLevel, int> sceneIndex, out int index)
        {
            index = -1;
            if (_closed || !IsLoading || _attempted) return false;
            _attempted = true;
            index = sceneIndex(Pending.Target);
            _dispatched = index >= 0;
            return _dispatched;
        }
        public bool Arrive(CampaignLaunchContext arrival, string scenePath, bool ready)
        {
            if (_closed || !IsLoading || !_dispatched || !ready || !Pending.Arrival.Equals(arrival)
                || Pending.Target.ScenePath != scenePath) return false;
            Current = arrival; _worldEpochFloor = arrival.Epoch; IsLoading = false; Pending = default;
            return true;
        }
        public void Close() { _closed = true; IsLoading = false; Pending = default; }
    }
}
