using System.Collections.Generic;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Memoria de la partida, nunca almacenamiento. Dos plazas personales: anfitrión y compañero.</summary>
    public sealed class EnergyCarry
    {
        public readonly struct Personal
        {
            public readonly float Energy;
            public readonly double Delay;
            public Personal(float energy, double delay) { Energy = energy; Delay = delay; }
        }
        public readonly struct World
        {
            public readonly EnergyWorldSnapshot Snapshot;
            public readonly EntityId[] Rewarded;
            public World(EnergyWorldSnapshot snapshot, EntityId[] rewarded) { Snapshot = snapshot; Rewarded = rewarded; }
        }
        private ulong _run;
        private readonly Dictionary<int, Personal> _personal = new Dictionary<int, Personal>();
        private readonly Dictionary<LevelId, World> _world = new Dictionary<LevelId, World>();
        public void Enter(ulong run)
        { if (_run == run) return; _run = run; _personal.Clear(); _world.Clear(); }
        public Personal GetPersonal(int slot, EnergySettings settings) => _personal.TryGetValue(slot, out var value)
            ? value : new Personal(settings.Initial, 0);
        public World GetWorld(LevelId level) => _world.TryGetValue(level, out var world) ? world : default;
        public void Observe(int slot, PlayerResourceSnapshot state, double now)
            => _personal[slot] = new Personal(state.Energy, System.Math.Max(0, state.RegenerationAt - now));
        public void Observe(LevelId level, EnergyPickupRules world) => _world[level] = new World(world.Snapshot, world.RewardedActors);
        public void RestoreRoles(float host, float companion)
        {
            _world.Clear(); _personal[1] = new Personal(host, 0); _personal[2] = new Personal(companion, 0);
        }
    }
}
