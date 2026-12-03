using Fracture.Contracts;
using Fracture.Gameplay;

namespace Fracture.Tests.EditMode
{
    internal static class D058EnergyTestData
    {
        internal static EnergySettings Settings => new EnergySettings(100, 100, 10, 20, 15, 25, 25, 20, 3, 5, 40, 20);
        internal static CampaignRuntimePorts Scope(CampaignSystems systems = CampaignSystems.Energy | CampaignSystems.BossPermissions)
        {
            var scope = new CampaignRuntimePorts(new CampaignFeatureProfile("D058.1", systems, new[] {
                new CampaignCatalogStamp("parts", 1), new CampaignCatalogStamp("recipes", 2), new CampaignCatalogStamp("shared-rules", 3) }), 58);
            scope.BindPermissions(new PermissionSource()); return scope;
        }
        private sealed class PermissionSource : IAbilityPermissionSource
        {
            public AbilityPermissionSnapshot Permissions => new AbilityPermissionSnapshot(AbilityPermissionMask.Push | AbilityPermissionMask.Gravity
                | AbilityPermissionMask.Magnetism | AbilityPermissionMask.Wind, 1);
            public event System.Action<AbilityPermissionSnapshot> PermissionsChanged { add { } remove { } }
        }
        internal static CampaignActionContext Context(CampaignRuntimePorts scope, ulong sequence, ulong player = 1,
            ulong generation = 1, ulong target = 0) => scope.Context(new CommandId(new PlayerId(player), sequence, generation),
                new EntityId(target), target == 0 ? 0UL : 1UL);
        internal static EnergyRules Player(ulong id = 1, float initial = 100)
        {
            var energy = new EnergyRules(new PlayerId(id), 1, Settings, initial); energy.Observe(1, true); return energy;
        }
        internal static EnergyObjectDefinition[] Catalog => new[] {
            new EnergyObjectDefinition(new EntityId(1), EnergyObjectKind.Capsule),
            new EnergyObjectDefinition(new EntityId(2), EnergyObjectKind.Breakable),
            new EnergyObjectDefinition(new EntityId(3), EnergyObjectKind.Capsule, new EntityId(2)) };
    }
}
