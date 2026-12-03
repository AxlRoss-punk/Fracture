using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Physics;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    /// <summary>Requiere Unity: adaptador Offline real, colliders, primer sólido y flancos de E.</summary>
    public sealed class D058EnergyCompositionTests
    {
        private GameObject _root;
        private EnergyData _data;
        private EnergyWorldData _catalog;
        private CampaignFeatureData _features;
        private AbilityData _ability;
        private CampaignRuntimePorts _scope;
        private Component _adapter;
        private EnergyRules Energy => (EnergyRules)_adapter.GetType().GetProperty("Energy").GetValue(_adapter);
        private EnergyPickupRules World => (EnergyPickupRules)_adapter.GetType().GetProperty("World").GetValue(_adapter);
        private void Call(string method, params object[] arguments)
        {
            try { _adapter.GetType().GetMethod(method).Invoke(_adapter, arguments); }
            catch (TargetInvocationException error) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw(); }
        }
        private EnergyPickup _loose, _released;
        private BreakableProp _fragile;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private GameObject Child(string name, Vector3 position)
        {
            var go = new GameObject(name); go.transform.SetParent(_root.transform, false); go.transform.localPosition = position; return go;
        }
        private EnergyPickup Capsule(string name, ulong id, Vector3 position)
        {
            var go = Child(name, position); var visible = new GameObject("Visible"); visible.transform.SetParent(go.transform, false);
            visible.AddComponent<BoxCollider>(); var pickup = go.AddComponent<EnergyPickup>();
            Set(pickup, "_catalog", _catalog); Set(pickup, "_catalogId", id); Set(pickup, "_visible", visible); return pickup;
        }
        [SetUp] public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("D058 B2 composición"); _root.transform.position = Vector3.one * 10000;
            _data = ScriptableObject.CreateInstance<EnergyData>(); _catalog = ScriptableObject.CreateInstance<EnergyWorldData>();
            Set(_catalog, "_level", LevelId.N1); Set(_catalog, "_entries", new[] {
                new EnergyWorldData.Entry { Id = 1, Kind = EnergyObjectKind.Capsule },
                new EnergyWorldData.Entry { Id = 2, Kind = EnergyObjectKind.Breakable },
                new EnergyWorldData.Entry { Id = 3, Kind = EnergyObjectKind.Capsule, ReleasedBy = 2 } });
            _loose = Capsule("Suelta", 1, new Vector3(3, 0, 2)); _released = Capsule("Liberada", 3, new Vector3(0, 0, 4));
            var config = Child("Recargas", Vector3.zero).AddComponent<EnergySceneConfig>();
            Set(config, "_data", _data); Set(config, "_catalog", _catalog); Set(config, "_capsules", new[] { _loose, _released });
            var propGo = Child("Frágil", Vector3.forward * 4); var rb = propGo.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var intact = new GameObject("Intacto"); intact.transform.SetParent(propGo.transform, false); intact.AddComponent<BoxCollider>();
            _fragile = propGo.AddComponent<BreakableProp>(); Set(_fragile, "_intact", intact);
            Set(_fragile, "_catalogId", 2UL);
            var props = Child("Frágiles", Vector3.zero).AddComponent<BreakableSceneConfig>(); Set(props, "_props", new[] { _fragile });
            var driverGo = Child("Conductor inactivo de prueba", Vector3.zero); driverGo.SetActive(false);
            var driver = driverGo.AddComponent(Type.GetType("Fracture.Offline.OfflineSimulationDriver, Fracture.Offline", true));
            _adapter = driverGo.AddComponent(Type.GetType("Fracture.Offline.OfflineResourceAdapter, Fracture.Offline", true));
            _features = ScriptableObject.CreateInstance<CampaignFeatureData>();
            Set(_features, "_systems", CampaignSystems.Energy | CampaignSystems.BossPermissions);
            Set(_features, "_catalogs", new[] { new CampaignFeatureData.CatalogEntry { Id = "parts", Signature = 1 },
                new CampaignFeatureData.CatalogEntry { Id = "recipes", Signature = 2 }, new CampaignFeatureData.CatalogEntry { Id = "shared-rules", Signature = 3 } });
            var featureConfig = Child("Perfil", Vector3.zero).AddComponent<CampaignFeatureSceneConfig>(); Set(featureConfig, "_data", _features);
            _scope = featureConfig.BindAuthority(driver, CampaignActionContext.RunKey(Guid.NewGuid()));
            Set(driver, "_features", featureConfig);
            _ability = ScriptableObject.CreateInstance<AbilityData>();
            var service = new AbilityService(new PlayerId(1), new UnusedWorld(), _ability);
            Set(driver, "<Abilities>k__BackingField", service); service.BindCampaign(_scope);
            Call("Initialize", driver); Call("BeginStep", new SimulationStep(0, .02f, 0), true, true, AbilityKind.BaseShot);
            UnityEngine.Physics.SyncTransforms();
        }
        [TearDown] public void TearDown()
        {
            Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_features); Object.DestroyImmediate(_ability);
        }
        private InteractionReason Interact(InteractionService service, ulong tick, bool held, Vector3 origin, EnergyPickup pickup)
        {
            var context = _scope.Context(new CommandId(new PlayerId(1), tick, 1), pickup.ActionTargetId, 1);
            return service.SimulateCampaign(new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 0, interactHeld: held), 1,
                origin, Vector3.forward, new SimulationStep(tick, .02f, tick), context).Reason;
        }
        [Test] public void RealRayAndELeaveFullCapsuleThenCollectItOnce()
        {
            var ray = Child("Rayo E", Vector3.zero).AddComponent<RaycastInteractionWorld>();
            var service = new InteractionService(new PlayerId(1), ray, 10); service.BindCampaign(_scope);
            Vector3 origin = _root.transform.position + Vector3.right * 3;
            Interact(service, 1, false, origin, _loose);
            Assert.That(Interact(service, 2, true, origin, _loose), Is.EqualTo(InteractionReason.ResourceFull));
            Assert.That(_scope.TryGetResources(new PlayerId(1), out var snapshot), Is.True); Assert.That(snapshot.Energy, Is.EqualTo(100));
            Energy.Restore(75, 0, 0);
            Interact(service, 3, false, origin, _loose);
            Assert.That(Interact(service, 4, true, origin, _loose), Is.EqualTo(InteractionReason.Activated));
            Assert.That(Energy.Resources.Energy, Is.EqualTo(100));
            Assert.That(EnergyPickupRules.IsAvailable(_catalog.Capture(), World.Snapshot, _loose.ActionTargetId), Is.False);
        }
        [Test] public void FirstSolidBlocksEAndDoesNotConsumeACapsule()
        {
            Energy.Restore(50, 0, 0);
            var wall = Child("Obstáculo", new Vector3(3, 0, 1)); wall.AddComponent<BoxCollider>(); UnityEngine.Physics.SyncTransforms();
            var service = new InteractionService(new PlayerId(1), Child("Rayo E", Vector3.zero).AddComponent<RaycastInteractionWorld>(), 10);
            service.BindCampaign(_scope); Vector3 origin = _root.transform.position + Vector3.right * 3;
            Interact(service, 1, false, origin, _loose);
            Assert.That(Interact(service, 2, true, origin, _loose), Is.EqualTo(InteractionReason.Blocked));
            Assert.That(Energy.Resources.Energy, Is.EqualTo(50));
        }
        [Test] public void FreeBaseShotBreaksRealPropAndReleasesItsSeparateCapsule()
        {
            Energy.Restore(50, 0, 0);
            var shot = new BaseShotService(_scope, new PlayerId(1), Child("Rayo base", Vector3.zero).AddComponent<BaseShotWorld>(),
                new BaseShotSettings(12, .4f, 3, 15, 1.5f));
            var context = _scope.Context(new CommandId(new PlayerId(1), 1, 1));
            Assert.That(shot.Fire(context, 1, true, _root.transform.position, Vector3.forward, new SimulationStep(1, .02f, 1)).Accepted, Is.True);
            Assert.That(World.IsBroken(new EntityId(2)), Is.True);
            Assert.That(EnergyPickupRules.IsAvailable(_catalog.Capture(), World.Snapshot, _released.ActionTargetId), Is.True);
            Assert.That(Energy.Resources.Energy, Is.EqualTo(50));
            Assert.That(_fragile.TryBaseShot(context), Is.False);
        }
        [Test] public void ResourceRestoreRequiresNewClosedAdmissionAndInvalidatesOldPickupIntent()
        {
            var old = _scope.Context(new CommandId(new PlayerId(1), 1, 1), _loose.ActionTargetId, 1);
            Assert.Throws<InvalidOperationException>(() => Call("RestoreResources", 12f, 3d, default(EnergyWorldSnapshot), null, 0d));
            _scope.InvalidateWorld(_scope.WorldEpoch + 1); Call("RestoreResources", 12f, 3d, default(EnergyWorldSnapshot), null, 0d); _scope.ResumeAfterRestore();
            Assert.That(World.Collect(old), Is.EqualTo(InteractionReason.Obsolete));
            Assert.That(Energy.Resources.Energy, Is.EqualTo(12));
        }
        [Test] public void AbilityServiceCancelsActualEnergyOnWorldRejectionAndChargesOnlyAcceptedEffect()
        {
            _scope.BindPermissions(new PushPermission()); var world = new ApplicableWorld();
            var service = new AbilityService(new PlayerId(1), world, _ability); service.BindCampaign(_scope);
            ActionResult Use(ulong sequence)
            {
                Call("BeginStep", new SimulationStep(sequence, .02f, sequence), true, true, AbilityKind.Push);
                var command = new CommandId(new PlayerId(1), sequence, 1);
                return service.Simulate(new AbilityRequest(command, AbilityKind.Push, Vector3.forward, context: _scope.Context(command)),
                    Vector3.zero, Vector3.forward, new SimulationStep(sequence, .02f, sequence));
            }
            Assert.That(Use(1).Reason, Is.EqualTo(ActionReason.ExcessiveMass)); Assert.That(Energy.Resources.Energy, Is.EqualTo(100));
            Assert.That(service.State.ReadyAt, Is.Zero);
            world.Accept = true;
            Assert.That(Use(2).Accepted, Is.True); Assert.That(Energy.Resources.Energy, Is.EqualTo(90));
            Assert.That(Use(2).Reason, Is.EqualTo(ActionReason.DuplicateOrObsolete)); Assert.That(Energy.Resources.Energy, Is.EqualTo(90));
            service.BindCampaign(null);
        }
        [Test] public void SharedSignatureIncludesBalanceAndAllThreeCatalogsWithCanonicalOrder()
        {
            var n2 = Object.Instantiate(_catalog); var n3 = Object.Instantiate(_catalog);
            try
            {
                Set(n2, "_level", LevelId.N2); Set(n3, "_level", LevelId.N3);
                ulong first = _data.CombineSignature(123, _catalog, n2, n3);
                Assert.That(_data.CombineSignature(123, n3, _catalog, n2), Is.EqualTo(first));
                Set(_data, "_capsule", 26f);
                Assert.That(_data.CombineSignature(123, _catalog, n2, n3), Is.Not.EqualTo(first));
            }
            finally { Object.DestroyImmediate(n2); Object.DestroyImmediate(n3); }
        }
        private sealed class PushPermission : IAbilityPermissionSource
        {
            public AbilityPermissionSnapshot Permissions => new AbilityPermissionSnapshot(AbilityPermissionMask.Push, 1);
            public event Action<AbilityPermissionSnapshot> PermissionsChanged { add { } remove { } }
        }
        private sealed class ApplicableWorld : IManipulationWorld
        {
            public bool Accept;
            private sealed class Target : IManipulable
            { public EntityId Id => new EntityId(7); public ManipulationCapabilities Capabilities => ManipulationCapabilities.Push; }
            public TargetQueryResult Query(in TargetQuery query) => new TargetQueryResult(TargetQueryReason.Valid, new Target());
            public ManipulationResult Apply(in ValidatedManipulation manipulation) => new ManipulationResult(Accept ? ActionReason.Accepted : ActionReason.ExcessiveMass);
        }
        private sealed class UnusedWorld : IManipulationWorld
        {
            public TargetQueryResult Query(in TargetQuery query) => default;
            public ManipulationResult Apply(in ValidatedManipulation manipulation) => default;
        }
    }
}
