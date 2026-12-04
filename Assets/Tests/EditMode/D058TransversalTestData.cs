using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    internal static class D058TransversalTestData
    {
        // EditMode no referencia directamente Fusion: mismo acceso que EquipmentNetworkInputTests.
        internal static object Mapper() => Activator.CreateInstance(Type.GetType(
            "Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true));
        internal static object Map(object mapper, PlayerInputFrame frame)
            => mapper.GetType().GetMethod("Map").Invoke(mapper, new object[] { frame, true });
        internal static T Field<T>(object input, string name)
            => (T)input.GetType().GetField(name).GetValue(input);
        internal static bool Button(object input, string name)
        {
            int index = (int)input.GetType().GetField(name).GetRawConstantValue();
            var buttons = input.GetType().GetField("Buttons").GetValue(input);
            var isSet = buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod
                && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType == typeof(int));
            return (bool)isSet.Invoke(buttons, new object[] { index });
        }
        internal static AbilityKind Selection(object input)
        {
            object[] args = { AbilityKind.None };
            Assert.That(input.GetType().GetMethod("TrySelection").Invoke(input, args), Is.True);
            return (AbilityKind)args[0];
        }
        internal static void SameInventory(WeaponRecipeCatalog catalog, WeaponInventorySnapshot actual,
            WeaponInventorySnapshot expected)
            => Assert.That(WeaponInventoryCodec.Encode(catalog, actual),
                Is.EqualTo(WeaponInventoryCodec.Encode(catalog, expected)));

        internal sealed class GrenadeWorld : IDisposable
        {
            internal sealed class PhysicsPort : IGrenadePhysics
            {
                public int Explosions;
                public bool TryExit(Vector3 origin, Vector3 forward, out Vector3 position)
                { position = origin + forward; return true; }
                public GrenadeFlight Advance(GrenadeFlight flight, in SimulationStep step, out bool lost)
                { lost = false; return flight; }
                public string Explode(GrenadeFlight flight, in SimulationStep step)
                { ++Explosions; return "Sin objetivos"; }
            }
            internal readonly WeaponRecipeCatalog Catalog = D058EquipmentTestData.Catalog();
            internal readonly CampaignRuntimePorts Scope = D058EnergyTestData.Scope(
                CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            internal readonly EquipmentRules Equipment;
            internal readonly PhysicsPort Physics = new PhysicsPort();
            internal readonly GrenadeRuntime Runtime;
            internal readonly LevelId Level;
            internal ulong FirstPart => (ulong)(int)Level * 1000 + 1;
            internal GrenadeWorld(LevelId level)
            {
                Level = level;
                Equipment = new EquipmentRules(Scope, Catalog, new WeaponProfile(.8f), level);
                ObservePlayers();
                var banks = Catalog[0].Parts.Concat(Catalog[1].Parts).Concat(Catalog[2].Parts)
                    .SelectMany(id => new[] { new PartRecoveryBank(id, 0, 1),
                        new PartRecoveryBank(id, 1, 1), new PartRecoveryBank(id, 2, 1) }).ToArray();
                Runtime = new GrenadeRuntime(Scope, Equipment, Catalog, level,
                    new GrenadeSettings(8, 2, 1, 4, .12f, .6f, 60, 6, 80, 100, 2.5f, 4,
                        -1, 3, 1, 25, .25f), banks, Physics, _ => 1, _ => true);
            }
            internal void ObservePlayers()
            {
                Equipment.ObservePlayer(new PlayerId(1), 2, 7, true);
                Equipment.ObservePlayer(new PlayerId(2), 2, 7, true);
            }
            internal CampaignActionContext Context(ulong player, ulong sequence, ulong part = 0, ulong targetGeneration = 1)
                => Scope.Context(new CommandId(new PlayerId(player), sequence, part == 0 ? 2UL : 7UL),
                    new EntityId(part), part == 0 ? 0UL : targetGeneration);
            internal WeaponPickupResult Collect(ulong part, ulong sequence, ulong player = 1, ulong generation = 1)
                => Equipment.Collect(Context(player, sequence, part, generation));
            internal bool Act(CampaignActionContext context, ulong revision, bool prepare, bool launch,
                SimulationStep step, AbilityKind? choice = null, MagneticPolarity sign = MagneticPolarity.Positive)
                => Runtime.Act(context, revision, prepare, launch, choice ?? Charge, sign,
                    Vector3.zero, Vector3.forward, step);
            internal AbilityKind Charge => Level == LevelId.N1 ? AbilityKind.Push
                : Level == LevelId.N2 ? AbilityKind.Magnetism : AbilityKind.Wind;
            public void Dispose() { Equipment.Dispose(); Scope.Close(); }
        }
    }
}
