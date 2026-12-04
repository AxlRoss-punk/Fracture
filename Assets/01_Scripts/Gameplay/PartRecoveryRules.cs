using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    public readonly struct PartRecoveryBank
    {
        public readonly ulong Part, Location, RequiredGate;
        public readonly int Segment;
        public PartRecoveryBank(ulong part, ulong location, int segment, ulong requiredGate = 0)
        { Part = part; Location = location; Segment = segment; RequiredGate = requiredGate; }
    }
    public static class PartRecoveryRules
    {
        /// <summary>Orden estable del catálogo; el siguiente ciclo rota sin repetir ubicación. Ocupación se prueba al aparecer.</summary>
        public static int Select(PartRecoveryBank[] banks, ulong part, ulong previousLocation, ulong cycle,
            int segment, Func<ulong, bool> gateOpen)
        {
            if (banks == null || banks.Length == 0 || cycle == 0 || segment <= 0) return -1;
            int start = (int)((cycle - 1) % (ulong)banks.Length);
            for (int offset = 0; offset < banks.Length; ++offset)
            {
                int i = (start + offset) % banks.Length; var bank = banks[i];
                if (bank.Part == part && bank.Location != previousLocation && bank.Segment == segment
                    && (bank.RequiredGate == 0 || gateOpen(bank.RequiredGate))) return i;
            }
            return -1;
        }
        public static WeaponInventorySnapshot Recover(WeaponInventorySnapshot state, PartRecoveryBank[] chosen)
        {
            var parts = state.Parts; int changed = 0;
            for (int i = 0; i < parts.Length; ++i)
                if (parts[i].State == WeaponPartState.ReservedForGrenade)
                {
                    int index = Array.FindIndex(chosen, b => b.Part == parts[i].Id);
                    if (index < 0 || chosen[index].Location == parts[i].LocationId || parts[i].Generation == ulong.MaxValue)
                        throw new ArgumentException("Recuperación sin alternativa nueva.");
                    parts[i] = new WeaponPartSnapshot(parts[i].Id, parts[i].Generation + 1, WeaponPartState.Available, chosen[index].Location);
                    ++changed;
                }
            if (changed != 2) throw new ArgumentException("Recuperación exige las dos reservas vigentes.");
            return new WeaponInventorySnapshot(checked(state.EquipmentRevision + 1), state.Weapons, parts, grenadeGeneration: state.GrenadeGeneration);
        }
    }
}
