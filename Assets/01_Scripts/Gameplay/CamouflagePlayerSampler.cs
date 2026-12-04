using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Historial por avatar, sin escena ni reloj propio. No cambia las reglas B7.</summary>
    public sealed class CamouflagePlayerSampler
    {
        private bool _observed, _active, _hasLast;
        private ulong _epoch;
        private int _generation;
        private Vector3 _last;
        public CamouflageState State { get; private set; }

        /// <summary>Vida, restauración o actividad nuevas descartan tiempos y desplazamiento anteriores.</summary>
        public bool Observe(ulong epoch, int generation, bool active)
        {
            bool changed = _observed && (_epoch != epoch || _generation != generation || _active != active);
            _observed = true; _epoch = epoch; _generation = generation; _active = active;
            if (changed) Reset();
            return changed;
        }

        public CamouflageState Step(in CamouflageSettings settings, Vector3 feet, bool inVolume,
            bool sprintHeld, bool moving, bool fired, float deltaTime)
        {
            if (!_active) return State;
            Vector3 delta = _hasLast ? feet - _last : Vector3.zero;
            delta.y = 0f;
            float speed = deltaTime > 0f ? delta.magnitude / deltaTime : 0f;
            var sample = new CamouflageSample(inVolume, speed, sprintHeld && moving, fired);
            var next = CamouflageRules.Step(settings, State, sample, deltaTime);
            _last = feet; _hasLast = true; State = next;
            return State;
        }

        private void Reset()
        {
            State = new CamouflageState(CamouflageStatus.Outside, 0, 0, checked(State.Revision + 1));
            _hasLast = false;
        }
    }
}
