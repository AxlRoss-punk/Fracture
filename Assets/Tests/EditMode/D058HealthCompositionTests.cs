using System;
using System.Collections.Generic;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>Compilan externamente; requieren Unity para ejecutar componentes y geometría reales.</summary>
    public sealed class D058HealthCompositionTests
    {
        private GameObject _root;
        private PlayerHealthSceneConfig _config;
        private PlayerHealthData _data;
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private static void Set(object obj, string name, object value)
            => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
        private T Data<T>() where T : ScriptableObject
        { var result = ScriptableObject.CreateInstance<T>(); _assets.Add(result); return result; }
        [SetUp] public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Health B5 prueba");
            _config = _root.AddComponent<PlayerHealthSceneConfig>(); _data = Data<PlayerHealthData>();
            Set(_config, "_data", _data);
        }
        [TearDown] public void TearDown()
        { Object.DestroyImmediate(_root); foreach (var data in _assets) Object.DestroyImmediate(data); _assets.Clear(); }
        private CampaignFeatureProfile Profile(CampaignSystems systems = (CampaignSystems)55, bool wrongSignature = false)
            => new CampaignFeatureProfile("D058.1", systems, new[] {
                new CampaignCatalogStamp("parts", 1), new CampaignCatalogStamp("recipes", 1), new CampaignCatalogStamp("shared-rules", 1),
                new CampaignCatalogStamp("health", wrongSignature ? 1 : _config.CombineSignature(14695981039346656037UL)) });
        private PlayerHazardVolume Hazard(ulong id, bool lethal = false)
        {
            var go = new GameObject("Peligro explícito"); go.transform.SetParent(_root.transform, false);
            var collider = go.AddComponent<BoxCollider>(); collider.isTrigger = true; collider.size = new Vector3(2, 2, 2);
            var hazard = go.AddComponent<PlayerHazardVolume>(); var data = Data<PlayerHazardData>();
            Set(data, "_lethal", lethal); Set(hazard, "_id", id); Set(hazard, "_data", data); Set(hazard, "_volume", collider);
            return hazard;
        }
        private void Declare(params PlayerHazardVolume[] hazards)
        {
            Set(_config, "_hazards", hazards);
            var data = new List<PlayerHazardData>(); foreach (var hazard in hazards) if (!data.Contains(hazard.Data)) data.Add(hazard.Data);
            Set(_config, "_hazardCatalog", data.ToArray());
        }
        [Test] public void CompleteHealthConfigurationResolvesForBothCompositions()
        { Assert.That(PlayerHealthSceneConfig.ResolveFor(_root.scene, Profile()), Is.SameAs(_config)); }
        [Test] public void LegacyIgnoresEvenAnIncompleteHealthConfiguration()
        { Set(_config, "_data", null); Assert.That(PlayerHealthSceneConfig.ResolveFor(_root.scene, CampaignFeatureProfile.Legacy), Is.Null); }
        [Test] public void HealthOffPreservesB4Behavior()
        { var profile = Profile((CampaignSystems)39); Set(_config, "_data", null); Assert.That(PlayerHealthSceneConfig.ResolveFor(_root.scene, profile), Is.Null); }
        [Test] public void HealthWithoutConfigFailsClosed()
        { var profile = Profile(); Object.DestroyImmediate(_config); Assert.Throws<ArgumentException>(() => PlayerHealthSceneConfig.ResolveFor(_root.scene, profile)); }
        [Test] public void DisabledConfigCannotTurnHealthIntoLegacy()
        { var profile = Profile(); _config.enabled = false; Assert.Throws<ArgumentException>(() => PlayerHealthSceneConfig.ResolveFor(_root.scene, profile)); }
        [Test] public void DuplicateConfigsAreRejected()
        {
            var profile = Profile(); var go = new GameObject("Otro Health"); go.transform.SetParent(_root.transform);
            go.AddComponent<PlayerHealthSceneConfig>(); Assert.Throws<ArgumentException>(() => PlayerHealthSceneConfig.ResolveFor(_root.scene, profile));
        }
        [Test] public void HealthRequiresManualSavesAndAllPreviousBlocks()
        { Assert.Throws<ArgumentException>(() => _config.Validate(Profile(CampaignSystems.Health))); }
        [Test] public void UnsignedHealthBalanceIsRejected()
        { Assert.Throws<ArgumentException>(() => _config.Validate(Profile(wrongSignature: true))); }
        [Test] public void MissingDataIsRejected()
        { var profile = Profile(); Set(_config, "_data", null); Assert.Throws<ArgumentException>(() => _config.Validate(profile)); }
        [Test] public void UndeclaredHazardsCannotBecomeHiddenDamageSources()
        { var profile = Profile(); Hazard(1); Assert.Throws<ArgumentException>(() => _config.Validate(profile)); }
        [Test] public void DuplicateHazardIdentityIsRejected()
        { Declare(Hazard(1), Hazard(1)); Assert.Throws<ArgumentException>(() => _config.Validate(Profile())); }
        [Test] public void NonTriggerHazardIsRejected()
        {
            var hazard = Hazard(1); Declare(hazard); hazard.GetComponent<BoxCollider>().isTrigger = false;
            Assert.Throws<ArgumentException>(() => _config.Validate(Profile()));
        }
        [Test] public void ContactUsesTheSameRulesInOfflineAndHostSamples()
        {
            var hazard = Hazard(1); Declare(hazard); _config.Validate(Profile());
            var offline = new PlayerHealthRules(new PlayerId(1), _config.Settings);
            var host = new PlayerHealthRules(new PlayerId(2), _config.Settings);
            for (int i = 0; i < 3; ++i)
            { _config.Sample(offline, Vector3.zero, i, false); _config.Sample(host, Vector3.zero, i, false); }
            Assert.That(offline.Snapshot.Health, Is.EqualTo(25)); Assert.That(host.Snapshot.Health, Is.EqualTo(25));
        }
        [Test] public void RotatedVolumeUsesItsRealShapeRatherThanWorldBounds()
        {
            var hazard = Hazard(1); hazard.transform.rotation = Quaternion.Euler(0, 45, 0);
            hazard.transform.localScale = new Vector3(4, 1, 1);
            Assert.That(hazard.Contains(hazard.transform.TransformPoint(new Vector3(.9f, 0, .9f))), Is.True);
            Assert.That(hazard.Contains(hazard.transform.TransformPoint(new Vector3(0, 0, 1.1f))), Is.False);
        }
        [Test] public void LethalVolumeIgnoresGraceButCannotDamageAnEnemy()
        {
            Declare(Hazard(1, true)); _config.Validate(Profile());
            var health = new PlayerHealthRules(new PlayerId(1), _config.Settings);
            _config.Sample(health, Vector3.zero, 0, true); Assert.That(health.Snapshot.Health, Is.Zero);
        }
        [Test] public void LifeAndHealthBalanceMustAgreeBeforeActivation()
        {
            var life = Data<PlayerLifeData>(); Assert.DoesNotThrow(() => _data.ValidateLife(life));
            Set(life, "_graceDuration", 2f); Assert.Throws<ArgumentException>(() => _data.ValidateLife(life));
        }
    }
}
