using System;
using Fracture.Contracts;

namespace Fracture.AI
{
    /// <summary>
    /// D-062: emboscada al recoger una parte, compartida Offline/host (D-041). Cada ranura liga un Centinela a una parte;
    /// está despierto si la parte no está Available. El estado se deriva siempre del inventario común (sin estado de red
    /// propio); el pulso solo sale en la transición Available→no Available observada dentro de la misma época del mundo.
    /// Restaurar (época nueva), R completo, entrar tarde o reaparecer derivan el estado sin pulso.
    /// </summary>
    public sealed class AmbushRules
    {
        /// <summary>Sin captura durante el primer segundo tras despertar (solo robots de emboscada).</summary>
        public const float CatchGraceSeconds = 1f;
        public const string Notice = "¡Emboscada!";
        private readonly ulong[] _parts;
        private readonly bool[] _awake;
        private ulong _epoch;
        private bool _observed;

        /// <param name="partIds">Una entrada por ranura; dos robots pueden compartir parte.</param>
        public AmbushRules(ulong[] partIds)
        {
            if (partIds == null) throw new ArgumentNullException(nameof(partIds));
            foreach (ulong id in partIds) if (id == 0) throw new ArgumentException("Ranura de emboscada sin parte.", nameof(partIds));
            _parts = (ulong[])partIds.Clone();
            _awake = new bool[_parts.Length];
        }

        public int Count => _parts.Length;
        public ulong PartId(int slot) => _parts[slot];
        public bool HasObservation => _observed;
        /// <summary>Último veredicto derivado; antes de la primera foto, dormido.</summary>
        public bool IsAwake(int slot) => _observed && _awake[slot];

        /// <summary>Despierto si la parte existe y está recogida, reservada o instalada. Ausente: dormido.</summary>
        public static bool IsAwake(WeaponInventorySnapshot snapshot, ulong partId)
        {
            if (snapshot == null || partId == 0) return false;
            return IsAwake(snapshot.Parts, partId);
        }

        private static bool IsAwake(WeaponPartSnapshot[] parts, ulong partId)
        {
            foreach (var part in parts) if (part.Id == partId) return part.State != WeaponPartState.Available;
            return false;
        }

        /// <summary>
        /// Solo la autoridad (o la réplica, para el aviso del HUD) observa la foto actual. Escribe en
        /// <paramref name="pulses"/> qué ranuras despiertan ahora y devuelve cuántas. La primera foto y cualquier foto
        /// de otra época (restauración, R completo) solo derivan el estado.
        /// </summary>
        public int Observe(WeaponInventorySnapshot snapshot, ulong worldEpoch, bool[] pulses)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (pulses == null || pulses.Length < _parts.Length)
                throw new ArgumentException("Faltan casillas de pulso.", nameof(pulses));
            bool continuous = _observed && worldEpoch != 0 && worldEpoch == _epoch;
            var parts = snapshot.Parts;
            int count = 0;
            for (int i = 0; i < _parts.Length; ++i)
            {
                bool awake = IsAwake(parts, _parts[i]);
                pulses[i] = continuous && !_awake[i] && awake;
                if (pulses[i]) ++count;
                _awake[i] = awake;
            }
            _epoch = worldEpoch; _observed = true;
            return count;
        }

        /// <summary>Cambio de fuente o de autoridad: la siguiente foto vuelve a ser inicial (sin pulso).</summary>
        public void Reset()
        {
            _observed = false; _epoch = 0;
            Array.Clear(_awake, 0, _awake.Length);
        }

        /// <summary>Primer tick sin gracia. Bloquea exactamente ceil(seconds/delta) ticks, al menos uno.</summary>
        public static ulong GraceUntilTick(ulong tick, float deltaTime, float seconds)
        {
            if (!float.IsFinite(deltaTime) || deltaTime <= 0f || !float.IsFinite(seconds) || seconds <= 0f) return tick;
            double ticks = (double)seconds / deltaTime;
            ulong duration = (ulong)Math.Max(1d, Math.Ceiling(ticks - Math.Max(1d, ticks) * 1e-7d));
            return checked(tick + duration);
        }

        public static bool BlocksCatch(ulong tick, ulong graceUntilTick) => tick < graceUntilTick;
    }

    /// <summary>Flanco inactivo→activo dentro de una misma época; la primera foto y una época nueva no avisan (S2 de NEXUS).</summary>
    public sealed class AmbushEdge
    {
        private ulong _epoch;
        private bool _active, _observed;
        public bool Observe(ulong epoch, bool active)
        {
            bool edge = _observed && epoch == _epoch && !_active && active;
            _epoch = epoch; _active = active; _observed = true;
            return edge;
        }
        public void Reset() { _observed = _active = false; _epoch = 0; }
    }
}
