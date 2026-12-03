using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>Requiere el runner de Unity: adaptador Offline, SO, HUD y primer sólido reales.</summary>
    public sealed class D058EquipmentCompositionTests
    {
        private GameObject _root;
        private WeaponRecipeData _recipes;
        private WeaponProfileData _profile;
        private CampaignFeatureData _featureData;
        private AbilityData _ability;
        private CampaignFeatureSceneConfig _featureConfig;
        private EquipmentSceneConfig _config;
        private CampaignRuntimePorts _scope;
        private AbilityEconomyRules _budget;
        private Component _driver, _adapter;
        private PlayerInputReader _input;
        private InventoryView _hud;
        private WeaponPartPickup[] _parts;
        private EquipmentRules Rules => (EquipmentRules)_adapter.GetType().GetProperty("Rules").GetValue(_adapter);
        private static void Set(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static object Call(object target, string name, params object[] arguments)
        {
            try { return target.GetType().GetMethod(name).Invoke(target, arguments); }
            catch (TargetInvocationException error) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw(); return null; }
        }
        private GameObject Child(string name, Vector3 position)
        { var go = new GameObject(name); go.transform.SetParent(_root.transform, false); go.transform.localPosition = position; return go; }
        [SetUp] public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("D058 Equipment composición"); _root.transform.position = Vector3.one * 10000;
            _recipes = ScriptableObject.CreateInstance<WeaponRecipeData>(); _profile = ScriptableObject.CreateInstance<WeaponProfileData>();
            _featureData = ScriptableObject.CreateInstance<CampaignFeatureData>(); _ability = ScriptableObject.CreateInstance<AbilityData>();
            ulong signature = _recipes.CreateCatalog().Signature;
            Set(_featureData, "_systems", CampaignSystems.BossPermissions | CampaignSystems.Energy | CampaignSystems.Equipment);
            Set(_featureData, "_catalogs", new[] { new CampaignFeatureData.CatalogEntry { Id = "parts", Signature = signature },
                new CampaignFeatureData.CatalogEntry { Id = "recipes", Signature = signature },
                new CampaignFeatureData.CatalogEntry { Id = "shared-rules", Signature = 123 } });
            _featureConfig = Child("Config_D058", Vector3.zero).AddComponent<CampaignFeatureSceneConfig>(); Set(_featureConfig, "_data", _featureData);
            Set(Child("Jefes", Vector3.zero).AddComponent<BossUnlockSceneConfig>(), "_level", LevelId.N1);
            _config = Child("Partes_D058", Vector3.zero).AddComponent<EquipmentSceneConfig>();
            Set(_config, "_recipes", _recipes); Set(_config, "_profile", _profile);
            _parts = new WeaponPartPickup[3];
            for (int i = 0; i < _parts.Length; ++i)
            {
                var go = Child("Parte_" + (1001 + i), new Vector3(i * 3, 0, 2));
                var visual = new GameObject("Visible"); visual.transform.SetParent(go.transform, false); visual.AddComponent<BoxCollider>();
                _parts[i] = go.AddComponent<WeaponPartPickup>(); Set(_parts[i], "_catalog", _recipes);
                Set(_parts[i], "_partId", (ulong)(1001 + i)); Set(_parts[i], "_visible", visual);
            }
            Set(_config, "_parts", _parts);
            var actor = Child("Jugador", Vector3.zero); actor.SetActive(false);
            _input = actor.AddComponent<PlayerInputReader>();
            _driver = actor.AddComponent(Type.GetType("Fracture.Offline.OfflineSimulationDriver, Fracture.Offline", true));
            _adapter = actor.AddComponent(Type.GetType("Fracture.Offline.OfflineEquipmentAdapter, Fracture.Offline", true));
            _scope = _featureConfig.BindAuthority(_driver, CampaignActionContext.RunKey(Guid.NewGuid()));
            _scope.BindPermissions(new AllPermissions());
            _budget = new AbilityEconomyRules(_scope, D058EnergyTestData.Settings);
            _scope.BindBudget(_budget); Set(_driver, "_features", _featureConfig);
            var abilities = new AbilityService(new PlayerId(1), new UnusedWorld(), _ability);
            Set(_driver, "<Abilities>k__BackingField", abilities);
            Set(_driver, "<Interactions>k__BackingField", new InteractionService(new PlayerId(1), new RayStub(), 10));
            _hud = Child("Inventario_D058", Vector3.zero).AddComponent<InventoryView>(); Set(_adapter, "_hud", _hud);
            Initialize(); Begin(1); UnityEngine.Physics.SyncTransforms();
        }
        private void Initialize() => Call(_adapter, "Initialize", _driver, _input);
        private void Begin(ulong tick, AbilityKind kind = AbilityKind.BaseShot, ulong intent = 0, bool toggle = false)
            => Call(_adapter, "BeginStep", new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0,
                selectedAbility: kind, equipmentSequence: intent, toggleWeapon: toggle), new SimulationStep(tick, .02f, tick), true);
        [TearDown] public void TearDown()
        {
            Call(_adapter, "Shutdown"); Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_recipes); Object.DestroyImmediate(_profile); Object.DestroyImmediate(_featureData); Object.DestroyImmediate(_ability);
        }
        private InteractionReason E(InteractionService interaction, ulong tick, bool held, Vector3 origin)
        {
            var context = _scope.Context(new CommandId(new PlayerId(1), tick, 1), _parts[0].ActionTargetId, _parts[0].ActionTargetGeneration);
            return interaction.SimulateCampaign(new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, interactHeld: held), 1,
                origin, Vector3.forward, new SimulationStep(tick, .02f, tick), context).Reason;
        }
        [Test] public void RealRayPickupHidesSolidAndNeverGrantsPermissions()
        {
            var interaction = new InteractionService(new PlayerId(1), Child("Ray E", Vector3.zero).AddComponent<RaycastInteractionWorld>(), 10);
            interaction.BindCampaign(_scope); var permissions = _scope.Permissions;
            E(interaction, 1, false, _root.transform.position);
            Assert.That(E(interaction, 2, true, _root.transform.position), Is.EqualTo(InteractionReason.Activated));
            Assert.That(_parts[0].GetComponentInChildren<Collider>(), Is.Null);
            Assert.That(Rules.Snapshot.Parts[0].State, Is.EqualTo(WeaponPartState.Collected));
            Assert.That(_scope.Permissions.Granted, Is.EqualTo(permissions.Granted));
            Assert.That(_scope.Permissions.Revision, Is.EqualTo(permissions.Revision));
        }
        [Test] public void WallOcclusionProtectsActualPart()
        {
            Child("Muro", Vector3.forward).AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            var interaction = new InteractionService(new PlayerId(1), Child("Ray E", Vector3.zero).AddComponent<RaycastInteractionWorld>(), 10);
            interaction.BindCampaign(_scope); E(interaction, 1, false, _root.transform.position);
            Assert.That(E(interaction, 2, true, _root.transform.position), Is.EqualTo(InteractionReason.Blocked));
            Assert.That(Rules.Snapshot.Parts[0].State, Is.EqualTo(WeaponPartState.Available));
        }
        [Test] public void AdapterInstallsResolverAndBindsPersonalSelectionAndNonBlockingHud()
        {
            Assert.That(_budget.CostResolver, Is.SameAs(Rules));
            Begin(2, AbilityKind.Push, 1);
            Assert.That(Rules.SelectionFor(new PlayerId(1)).Selection.Weapon, Is.EqualTo(WeaponKind.Base));
            Assert.That(_budget.TryCost(_scope.Context(new CommandId(new PlayerId(1), 1, 1)), AbilityKind.Push, out float cost), Is.True);
            Assert.That(cost, Is.EqualTo(10));
            float timeScale = Time.timeScale; var cursor = Cursor.lockState;
            var toggled = (Action)typeof(PlayerInputReader).GetField("InventoryToggled", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_input);
            toggled(); Assert.That(_hud.IsOpen, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(timeScale)); Assert.That(Cursor.lockState, Is.EqualTo(cursor));
        }
        [Test] public void RestoreRetiresOldContextAndRebindsTheActualHudSource()
        {
            var old = _scope.Context(new CommandId(new PlayerId(1), 1, 1), _parts[0].ActionTargetId, 1);
            _scope.InvalidateWorld(_scope.WorldEpoch + 1);
            Call(_adapter, "RestoreEquipment", D058EquipmentTestData.Photo(WeaponPartState.Installed));
            _scope.ResumeAfterRestore(); Begin(2, AbilityKind.Gravity, 1);
            Assert.That(Rules.Collect(old), Is.EqualTo(WeaponPickupResult.Obsolete));
            Assert.That(Rules.SelectionFor(new PlayerId(1)).Selection.Weapon, Is.EqualTo(WeaponKind.KineticGravity));
            Assert.That(_budget.TryCost(_scope.Context(new CommandId(new PlayerId(1), 2, 1)), AbilityKind.Gravity, out float cost), Is.True);
            Assert.That(cost, Is.EqualTo(16));
        }
        [Test] public void IncompleteOrLegacyPickupCensusRejectsEquipmentConfiguration()
        {
            Set(_config, "_parts", new[] { _parts[0], _parts[1] });
            Assert.Throws<ArgumentException>(() => _config.CaptureParts(_scope.Profile));
            Set(_config, "_parts", _parts);
            Child("Pieza anterior", Vector3.zero).AddComponent<DevicePiecePickup>();
            Assert.Throws<ArgumentException>(() => _config.CaptureParts(_scope.Profile));
        }
        [Test] public void ProfileSignatureIncludesPreviousSystemsAndWeaponBalance()
        {
            ulong signature = _profile.CombineSignature(123, _recipes);
            Assert.That(_profile.CombineSignature(124, _recipes), Is.Not.EqualTo(signature));
            Set(_profile, "_consumptionMultiplier", .75f);
            Assert.That(_profile.CombineSignature(123, _recipes), Is.Not.EqualTo(signature));
            Set(_profile, "_consumptionMultiplier", .8f);
            Assert.That(_profile.CombineSignature(123, _recipes), Is.EqualTo(signature));
        }
        [Test] public void D058WithoutEquipmentLeavesExistingBudgetAndInputUntouched()
        {
            Call(_adapter, "Shutdown"); _scope.Close(); _featureConfig.Release(_driver);
            Set(_featureData, "_systems", CampaignSystems.BossPermissions | CampaignSystems.Energy);
            // El asset ya se copió a valores: una configuración distinta representa el nuevo arranque.
            Set(_featureConfig, "_profile", null);
            _scope = _featureConfig.BindAuthority(_driver, CampaignActionContext.RunKey(Guid.NewGuid()));
            var budget = _scope.Budget; Initialize();
            Assert.That(Rules, Is.Null); Assert.That(_scope.Budget, Is.SameAs(budget));
            Assert.That(typeof(PlayerInputReader).GetField("_equipmentEnabled", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_input), Is.False);
        }
        private sealed class AllPermissions : IAbilityPermissionSource
        {
            public AbilityPermissionSnapshot Permissions => D058EquipmentTestData.Permissions();
            public event Action<AbilityPermissionSnapshot> PermissionsChanged { add { } remove { } }
        }
        private sealed class UnusedWorld : IManipulationWorld
        {
            public TargetQueryResult Query(in TargetQuery query) => default;
            public ManipulationResult Apply(in ValidatedManipulation manipulation) => default;
        }
        private sealed class RayStub : IInteractionWorld
        { public InteractionQueryResult Query(in InteractionQuery query) => default; }
    }
}
