using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Aviso → ejecución → reposo. Los instantes son ticks absolutos, sin relojes de Unity.</summary>
    public sealed class NexusActionSequence
    {
        public NexusAction State { get; private set; }
        public ulong Until { get; private set; }
        private ulong _executeAt, _period, _warning, _duration;
        private bool _once, _finished;
        public void Reset(ulong start, ulong delay, ulong warning, ulong duration, ulong period = 0)
        {
            _executeAt = checked(start + delay); _period = period; _warning = warning; _duration = duration;
            _once = period == 0; _finished = false; State = NexusAction.Rest; Until = _executeAt - warning;
        }
        public bool Advance(ulong tick)
        {
            if (_finished) return false;
            if (State == NexusAction.Executing && tick >= Until)
            {
                State = NexusAction.Rest;
                if (_once) { _finished = true; Until = 0; return false; }
                _executeAt = checked(_executeAt + _period);
                Until = _executeAt - _warning;
            }
            if (State == NexusAction.Rest && tick >= _executeAt - _warning)
            { State = NexusAction.Warning; Until = _executeAt; }
            if (State != NexusAction.Warning || tick < _executeAt) return false;
            State = NexusAction.Executing; Until = checked(tick + _duration); return true;
        }
        public void Cancel() { State = NexusAction.Rest; Until = 0; _finished = true; }
        public void Skip(ulong tick)
        {
            if (_once) { Cancel(); return; }
            State = NexusAction.Rest; _executeAt = checked(tick + _period); Until = _executeAt - _warning;
        }
    }
}
