using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Reserva de salud por rol de la sesión. Cambiar de nivel o reconectar no cura.</summary>
    public sealed class PlayerHealthCarry
    {
        private ulong _run;
        private readonly float?[] _health = new float?[2];
        private readonly ulong[] _generations = new ulong[2];
        public void Enter(ulong run)
        {
            if (run == 0) throw new ArgumentException("Partida sin identidad.");
            if (_run == run) return;
            _run = run; _health[0] = _health[1] = null; _generations[0] = _generations[1] = 0;
        }
        public float Get(CampaignPlayerRole role, float maximum) => _health[(int)role] ?? maximum;
        public void Observe(CampaignPlayerRole role, float health) => _health[(int)role] = health;
        public ulong Generation(CampaignPlayerRole role) => _generations[(int)role];
        public void ObserveGeneration(CampaignPlayerRole role, ulong generation)
            => _generations[(int)role] = Math.Max(_generations[(int)role], generation);
        public void RestoreRoles(float maximum) { _health[0] = _health[1] = maximum; }
    }
}
