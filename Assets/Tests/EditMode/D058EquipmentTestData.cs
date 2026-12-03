using System;
using Fracture.Contracts;
using Fracture.Gameplay;

namespace Fracture.Tests.EditMode
{
    internal static class D058EquipmentTestData
    {
        public static readonly PlayerId Player = new PlayerId(1);
        public static AbilityPermissionSnapshot Permissions(ulong revision = 1)
            => new AbilityPermissionSnapshot((AbilityPermissionMask)15, revision);
        public static WeaponRecipeCatalog Catalog() => new WeaponRecipeCatalog(new[]
        {
            new WeaponRecipeDefinition(WeaponKind.KineticGravity, LevelId.N1, new ulong[] { 1001, 1002, 1003 }),
            new WeaponRecipeDefinition(WeaponKind.Magnetic, LevelId.N2, new ulong[] { 2001, 2002, 2003 }),
            new WeaponRecipeDefinition(WeaponKind.Wind, LevelId.N3, new ulong[] { 3001, 3002, 3003 })
        });
        public static WeaponInventoryRules Rules(LevelId level = LevelId.N1, WeaponInventorySnapshot inherited = null)
        {
            var rules = new WeaponInventoryRules(Catalog(), level, 10, 20, inherited);
            rules.ObservePlayer(Player, 1, true); return rules;
        }
        public static CampaignActionContext Context(ulong part, ulong sequence = 1, ulong targetGeneration = 1,
            ulong run = 10, ulong epoch = 20, ulong generation = 1, ulong player = 1)
            => new CampaignActionContext(run, epoch, new CommandId(new PlayerId(player), sequence, generation),
                new EntityId(part), targetGeneration);
        public static WeaponInventorySnapshot Photo(WeaponPartState n1, ulong revision = 1, ulong generation = 1,
            bool grenade = false, ulong location = 0)
        {
            var parts = WeaponInventoryRules.CreateInitial(Catalog()).Parts;
            for (int i = 0; i < 3; ++i)
                parts[i] = new WeaponPartSnapshot(parts[i].Id, generation,
                    grenade && i < 2 ? WeaponPartState.ReservedForGrenade : n1, location);
            return new WeaponInventorySnapshot(revision, n1 == WeaponPartState.Installed
                ? InstalledWeapons.KineticGravity : InstalledWeapons.None, parts,
                grenade, grenade ? AbilityKind.Push : AbilityKind.None, grenade ? 3UL : 0UL);
        }
        public static WeaponInventorySnapshot AllInstalled()
        {
            var parts = WeaponInventoryRules.CreateInitial(Catalog()).Parts;
            for (int i = 0; i < parts.Length; ++i)
                parts[i] = new WeaponPartSnapshot(parts[i].Id, 1, WeaponPartState.Installed);
            return new WeaponInventorySnapshot(5, (InstalledWeapons)7, parts);
        }
    }
}
