using System;

namespace Fracture.UI
{
    /// <summary>Convierte cambios confirmados en sonidos; primera observación y reinicio son silenciosos.</summary>
    public sealed class FeedbackAudioHistory
    {
        private bool _hasBaseline, _first, _second, _completed, _downed;
        private uint _restart;
        private int _generation, _push, _gravity;

        public void Reset() => _hasBaseline = false;

        public void Observe(uint restart, bool first, bool second, bool completed, bool downed,
            int generation, int push, int gravity, Action<SoundCue> cue)
        {
            if (_hasBaseline && restart == _restart)
            {
                if ((first && !_first) || (second && !_second)) cue(SoundCue.Activate);
                if (completed && !_completed) cue(SoundCue.Victory);
                if (downed && !_downed) cue(SoundCue.Down);
                else if (!downed && (_downed || generation != _generation)) cue(SoundCue.Respawn);
                if (push != _push && push > 0) cue(SoundCue.Push);
                if (gravity != _gravity && gravity > 0) cue(SoundCue.Gravity);
            }
            _hasBaseline = true;
            _restart = restart;
            _first = first; _second = second; _completed = completed; _downed = downed;
            _generation = generation; _push = push; _gravity = gravity;
        }
    }
}
