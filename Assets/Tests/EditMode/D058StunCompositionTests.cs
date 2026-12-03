using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    /// <summary>Adaptador real en EditMode. No acredita navegación ni impactos PhysX en una build.</summary>
    public sealed class D058StunCompositionTests
    {
        private GameObject _root;
        private SentinelData _data;
        private SentinelController _actor;
        private Rigidbody _body;
        private static void Field(object target, string name, object value)
            => target.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .02f, tick * .02);
        private CampaignActionContext Context(ulong epoch = 1) => new CampaignActionContext(1, epoch,
            new CommandId(new PlayerId(1), 1, 1), new EntityId(42), epoch);
        [SetUp] public void SetUp()
        {
            _root = new GameObject("D058 stun adapter"); _root.SetActive(false); _root.transform.position = Vector3.one * 10000;
            _data = ScriptableObject.CreateInstance<SentinelData>(); Field(_data, "_occluderMask", (LayerMask)1);
            var agent = _root.AddComponent<NavMeshAgent>(); agent.enabled = false;
            _body = _root.AddComponent<Rigidbody>(); _body.isKinematic = true;
            var collider = _root.AddComponent<BoxCollider>();
            var manipulable = _root.AddComponent<ManipulableBody>();
            _actor = _root.AddComponent<SentinelController>();
            Field(_actor, "_data", _data); Field(_actor, "_entityId", 42UL);
            Field(_actor, "_patrolPoints", new[] { _root.transform });
            Field(_actor, "_brain", new SentinelBrain(_data, new[] { _root.transform.position }));
            Field(_actor, "_body", _body); Field(_actor, "_agent", agent);
            Field(_actor, "_manipulable", manipulable); Field(_actor, "_colliders", new Collider[] { collider });
            _root.SetActive(true); _actor.ConfigureCampaignStun(1, 1);
        }
        [TearDown] public void TearDown() { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }
        [Test] public void StunDoesNotReplaceManipulatedVelocityOrGravity()
        {
            Assert.That(_actor.PrepareForManipulation(ManipulationCapabilities.Push), Is.True);
            _body.useGravity = false; _body.linearVelocity = Vector3.forward * 3;
            Assert.That(_actor.TryStun(Context(), Step(1), 999), Is.True);
            Assert.That(_body.isKinematic, Is.False); Assert.That(_body.useGravity, Is.False);
            Assert.That(_body.linearVelocity, Is.EqualTo(Vector3.forward * 3));
            Assert.That(_actor.Stun.ExpiresTick, Is.EqualTo(76), "La resistencia del actor prevalece sobre el parámetro del solicitante.");
        }
        [Test] public void StunAndItsExpirationKeepAdhesionAndPoseIntact()
        {
            _actor.ApplyAdhesion(MagneticPolarity.Positive, 1000, Step(0)); Vector3 pose = _body.position;
            Assert.That(_actor.TryStun(Context(), Step(1), 0), Is.True);
            _actor.Simulate(Step(76));
            Assert.That(_actor.IsAdhered && _body.isKinematic, Is.True);
            Assert.That(_actor.Polarity, Is.EqualTo(MagneticPolarity.Positive)); Assert.That(_body.position, Is.EqualTo(pose));
        }
        [Test] public void NavigatingActorResumesSearchAtTheSamePositionAfterExpiration()
        {
            Vector3 pose = _body.position;
            Assert.That(_actor.TryStun(Context(), Step(1), 0), Is.True); _actor.Simulate(Step(76));
            Assert.That(_actor.State, Is.EqualTo(SentinelState.Search)); Assert.That(_body.position, Is.EqualTo(pose));
            Assert.That(_actor.IsStunned, Is.False);
        }
        [Test] public void ConfirmedEnvironmentalEvidenceOverridesStunAndRejectsFurtherShots()
        {
            Assert.That(_actor.TryStun(Context(), Step(1), 0), Is.True);
            // Inyección exclusiva del test: la validación del impacto real sigue pendiente de QA/build.
            Field(_actor, "_hasImpact", true); Field(_actor, "_impactor", new EntityId(9)); _actor.Simulate(Step(2));
            Assert.That(_actor.State, Is.EqualTo(SentinelState.Neutralized)); Assert.That(_actor.IsStunned, Is.False);
            Assert.That(_actor.TryStun(Context(), Step(200), 0), Is.False);
        }
        [Test] public void GuardianAtStartPolicyOnlyChangesActivationWhenD058IsBound()
        {
            Field(_data, "_kind", SentinelKind.Guardian); Field(_data, "_bodyMassOverride", 120f);
            Field(_data, "_activationPolicy", SentinelActivationPolicy.AtStart);
            Assert.That(_actor.ConfigureWorld(new[] { _root.transform }, new BoxCollider[0], new Pose(_body.position, _body.rotation)), Is.True);
            _actor.AdvanceGuardianEncounter(false); Assert.That(_actor.EncounterActive, Is.False, "Ruta anterior sin conexión D-058.");
            _actor.ConfigureCampaignStun(1, 2); Assert.That(_actor.EncounterActive, Is.True);
        }
    }
}
