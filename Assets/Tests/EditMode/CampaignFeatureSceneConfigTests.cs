using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignFeatureSceneConfigTests
    {
        private GameObject _root;
        private CampaignFeatureData _data;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        [SetUp] public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("D058 B0"); _data = ScriptableObject.CreateInstance<CampaignFeatureData>();
        }
        [TearDown] public void TearDown() { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }
        private CampaignFeatureSceneConfig Config()
        {
            var config = _root.AddComponent<CampaignFeatureSceneConfig>();
            Set(config, "_data", _data);
            Set(_data, "_catalogs", new[]
            {
                new CampaignFeatureData.CatalogEntry { Id = "parts", Signature = 91 },
                new CampaignFeatureData.CatalogEntry { Id = "recipes", Signature = 31 },
                new CampaignFeatureData.CatalogEntry { Id = "shared-rules", Signature = 81 }
            });
            return config;
        }
        [Test]
        public void SceneWithoutMarkerRemainsLegacyAndUnconfiguredD058AssetCannotStart()
        {
            Assert.That(CampaignFeatureSceneConfig.TryResolve(_root.scene, out var config, out var profile, out _), Is.True);
            Assert.That(config, Is.Null); Assert.That(profile, Is.SameAs(CampaignFeatureProfile.Legacy));
            Assert.Throws<ArgumentException>(() => _data.CreateProfile());
            var marker = _root.AddComponent<CampaignFeatureSceneConfig>();
            int notices = 0; marker.CompatibilityRejected += _ => ++notices;
            Assert.That(CampaignFeatureSceneConfig.TryResolve(_root.scene, out _, out _, out string diagnostic), Is.False);
            Assert.That(diagnostic, Is.Not.Empty); Assert.That(notices, Is.EqualTo(1)); Assert.That(marker.Runtime, Is.Null);
        }
        [Test]
        public void D058CannotSilentlyUseALegacyAssetOrAnInactiveMarker()
        {
            var config = Config(); Set(_data, "_ruleset", CampaignRuleset.Legacy);
            Assert.That(CampaignFeatureSceneConfig.TryResolve(_root.scene, out _, out _, out _), Is.False);
            Set(_data, "_ruleset", CampaignRuleset.D058); config.enabled = false;
            Assert.That(CampaignFeatureSceneConfig.TryResolve(_root.scene, out _, out _, out _), Is.False);
        }
        [Test]
        public void RuntimeCopiesTheSORejectsAnotherWriterAndNeverInfersPermissionsFromOldParts()
        {
            var config = Config(); var owner = new object(); var ports = config.BindAuthority(owner, 7);
            ulong signature = ports.Profile.Signature; Set(_data, "_contentVersion", "changed-after-start");
            Assert.That(ports.Profile.Signature, Is.EqualTo(signature));
            Assert.That(ports.Permissions.Allows(AbilityKind.Push), Is.False);
            Assert.Throws<InvalidOperationException>(() => config.BindAuthority(new object()));
            config.Release(new object()); Assert.That(config.Runtime, Is.SameAs(ports));
            config.Release(owner); Assert.That(ports.AdmissionOpen, Is.False); Assert.That(config.Runtime, Is.Null);
        }
        [Test]
        public void ReplicaRequiresTheHostsSignatureAndRetainsLateJoinScopeWithoutGrantingPermissions()
        {
            var config = Config(); var owner = new object(); var profile = _data.CreateProfile();
            Assert.Throws<ArgumentException>(() => config.ObserveReplica(owner, CampaignRuleset.D058, profile.Signature + 1, 10, 3));
            config.ObserveReplica(owner, CampaignRuleset.D058, profile.Signature, 10, 3);
            Assert.That(config.Runtime.RunId, Is.EqualTo(10UL)); Assert.That(config.Runtime.WorldEpoch, Is.EqualTo(3UL));
            Assert.That(config.Runtime.Permissions.Allows(AbilityKind.Push), Is.False);
            var old = config.Runtime.Context(new CommandId(new PlayerId(1), 1, 1));
            config.ObserveReplica(owner, CampaignRuleset.D058, profile.Signature, 10, 4);
            Assert.That(config.Runtime.Accepts(old, new PlayerId(1), 1), Is.False);
            Assert.Throws<ArgumentException>(() => config.ObserveReplica(owner, CampaignRuleset.D058, profile.Signature, 10, 3));
        }
        [Test]
        public void NoTwoFeatureMarkersCanChooseDifferentProfilesForTheSameScene()
        {
            Config(); var other = new GameObject("otro perfil");
            try
            {
                other.AddComponent<CampaignFeatureSceneConfig>();
                Assert.That(CampaignFeatureSceneConfig.TryResolve(_root.scene, out _, out _, out _), Is.False);
            }
            finally { Object.DestroyImmediate(other); }
        }
    }
}
