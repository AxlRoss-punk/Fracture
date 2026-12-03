using Fracture.Contracts;

namespace Fracture.Missions
{
    /// <summary>Memoria de la sesión entre escenas. No concede por nivel ni escribe guardados.</summary>
    public sealed class BossProgressionCarry
    {
        private ulong _run;
        private LevelId _level;
        private byte _current, _entry;
        public byte Enter(ulong run, LevelId level)
        {
            if (run != _run) { _run = run; _level = LevelId.None; _current = _entry = 0; }
            if (_level != level) { _level = level; _entry = _current; }
            else _current = _entry; // R completo repite el nivel con la foto de entrada.
            return _current;
        }
        public void Observe(BossProgressionSnapshot snapshot)
        { if (snapshot.RunId == _run) _current = snapshot.DefeatedMask; }
    }
}
