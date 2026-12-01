using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class NexusAmbientRulesTests
    {
        [TestCase(NexusPhase.F1, 107f / 255f, 79f / 255f, 160f / 255f)]
        [TestCase(NexusPhase.Transition, 107f / 255f * .45f, 79f / 255f * .45f, 160f / 255f * .45f)]
        [TestCase(NexusPhase.F2, 90f / 255f, 20f / 255f, 24f / 255f)]
        [TestCase(NexusPhase.Stopped, 58f / 255f, 61f / 255f, 68f / 255f)]
        public void PhaseSelectsAmbientPalette(NexusPhase phase, float r, float g, float b)
            => AssertColor(new Color(r, g, b), NexusAmbientRules.TargetColor(phase));

        [TestCase(true, 7ul, 7ul, 1, 2, true)]
        [TestCase(true, 7ul, 7ul, 1, 1, false)]
        [TestCase(true, 7ul, 7ul, 2, 1, false)]
        [TestCase(true, 7ul, 8ul, 1, 2, false)]
        [TestCase(true, 7ul, 8ul, 2, 0, false)]
        [TestCase(false, 0ul, 0ul, 0, 2, false)]
        public void ImpactNeedsPreviousSnapshotSameEpochAndIncrease(bool hasPrevious, ulong previousEpoch,
            ulong currentEpoch, int previousImpacts, int currentImpacts, bool expected)
        {
            var previous = new NexusSnapshot { Epoch = previousEpoch, Impacts = previousImpacts };
            var current = new NexusSnapshot { Epoch = currentEpoch, Impacts = currentImpacts };
            Assert.That(NexusAmbientRules.IsNewImpact(hasPrevious, previous, current), Is.EqualTo(expected));
        }

        [Test]
        public void ImpactPulseIsBriefAndDecays()
        {
            Assert.That(NexusAmbientRules.ImpactPulse(-1f), Is.Zero);
            Assert.That(NexusAmbientRules.ImpactPulse(float.PositiveInfinity), Is.Zero);
            Assert.That(NexusAmbientRules.ImpactPulse(0f), Is.EqualTo(1f));
            Assert.That(NexusAmbientRules.ImpactPulse(NexusAmbientRules.ImpactDuration / 2f), Is.EqualTo(.5f).Within(.00001f));
            Assert.That(NexusAmbientRules.ImpactPulse(NexusAmbientRules.ImpactDuration), Is.Zero);
            Assert.That(NexusAmbientRules.ImpactPulse(1f), Is.Zero);
        }

        [Test]
        public void OnlyStunnedStateFlickers()
        {
            Assert.That(NexusAmbientRules.StunFactor(false, 0f), Is.EqualTo(1f));
            Assert.That(NexusAmbientRules.StunFactor(false, 1f / 4f), Is.EqualTo(1f));
            Assert.That(NexusAmbientRules.StunFactor(true, 0f), Is.EqualTo(1f));
            Assert.That(NexusAmbientRules.StunFactor(true, 1f / 4f), Is.EqualTo(.35f).Within(.00001f));
            var state = new NexusSnapshot { Phase = NexusPhase.F1, Tick = 5, StunnedUntil = 6 };
            NexusAmbientRules.Evaluate(state, 1f / 6f, float.PositiveInfinity, out Color stunned, out _);
            state.Tick = 6;
            NexusAmbientRules.Evaluate(state, 1f / 6f, float.PositiveInfinity, out Color recovered, out _);
            Assert.That(stunned.maxColorComponent, Is.LessThan(recovered.maxColorComponent));
        }

        [Test]
        public void TransitionBreathesSlowlyAndF2HasStrongerEmission()
        {
            float low = NexusAmbientRules.PhaseEmission(NexusPhase.Transition, 2.25f);
            float high = NexusAmbientRules.PhaseEmission(NexusPhase.Transition, .75f);
            Assert.That(low, Is.EqualTo(.12f).Within(.00001f));
            Assert.That(high, Is.EqualTo(.24f).Within(.00001f));
            Assert.That(NexusAmbientRules.PhaseEmission(NexusPhase.Transition, 3.75f), Is.EqualTo(high).Within(.00001f));
            Assert.That(NexusAmbientRules.PhaseEmission(NexusPhase.F2, 0f),
                Is.GreaterThan(NexusAmbientRules.PhaseEmission(NexusPhase.F1, 0f)));
            NexusAmbientRules.Evaluate(new NexusSnapshot { Phase = NexusPhase.F1 }, 0f,
                float.PositiveInfinity, out _, out Color f1);
            NexusAmbientRules.Evaluate(new NexusSnapshot { Phase = NexusPhase.F2 }, 0f,
                float.PositiveInfinity, out _, out Color f2);
            Assert.That(f2.maxColorComponent, Is.GreaterThan(f1.maxColorComponent));
            Assert.That(f2.maxColorComponent, Is.LessThan(1f));
        }

        [Test]
        public void StoppedIsGreyWithoutEmissionEvenWithImpactAndStun()
        {
            var state = new NexusSnapshot { Phase = NexusPhase.Stopped, StunnedUntil = 10 };
            NexusAmbientRules.Evaluate(state, 1f / 6f, 0f, out Color color, out Color emission);
            AssertColor(NexusAmbientRules.TargetColor(NexusPhase.Stopped), color);
            AssertColor(Color.black, emission);
        }

        [TestCase(NexusPhase.F1, true)]
        [TestCase(NexusPhase.F2, true)]
        [TestCase(NexusPhase.Transition, false)]
        [TestCase(NexusPhase.Stopped, false)]
        public void RingOnlyAppearsInActivePhases(NexusPhase phase, bool visible)
            => Assert.That(NexusAmbientRules.RingVisible(phase), Is.EqualTo(visible));

        internal static void AssertColor(Color expected, Color actual)
        {
            Assert.That(actual.r, Is.EqualTo(expected.r).Within(.00001f));
            Assert.That(actual.g, Is.EqualTo(expected.g).Within(.00001f));
            Assert.That(actual.b, Is.EqualTo(expected.b).Within(.00001f));
            Assert.That(actual.a, Is.EqualTo(expected.a).Within(.00001f));
        }
    }

    public sealed class NexusAmbientViewTests
    {
        private GameObject _root;
        private NexusAmbientFakeSource _source;
        private NexusAmbientView _view;
        private MeshRenderer _renderer;
        private LineRenderer _ring;
        private MaterialPropertyBlock _block;

        [SetUp]
        public void SetUp()
        {
            _block = new MaterialPropertyBlock();
            _root = new GameObject("NexusAmbient_Test");
            _root.SetActive(false);
            _source = _root.AddComponent<NexusAmbientFakeSource>();
            _renderer = _root.AddComponent<MeshRenderer>();
            var ringObject = new GameObject("Ring");
            ringObject.transform.SetParent(_root.transform, false);
            _ring = ringObject.AddComponent<LineRenderer>();
            _view = _root.AddComponent<NexusAmbientView>();
            SetField("_source", _source);
            SetField("_coreRenderers", new Renderer[] { _renderer });
            SetField("_energyRing", _ring);
        }

        [TearDown]
        public void TearDown()
        {
            if (_source && _source.SubscriberCount > 0) Lifecycle("OnDisable");
            if (_root) UnityEngine.Object.DestroyImmediate(_root);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BindsFirstSnapshotWithoutPulseAndUnsubscribesOnDisable(bool hasSnapshotOnEnable)
        {
            var state = new NexusSnapshot { Epoch = 3, Phase = NexusPhase.F1, Impacts = 2 };
            if (hasSnapshotOnEnable) _source.Publish(state);
            Lifecycle("OnEnable");
            Assert.That(_source.SubscriberCount, Is.EqualTo(1));
            if (!hasSnapshotOnEnable)
            {
                Assert.That(_ring.enabled, Is.False);
                _source.Publish(state);
            }
            AssertBaseline(state);
            Assert.That(_ring.enabled, Is.True);

            ++state.Impacts;
            _source.Publish(state);
            Assert.That(Emission().maxColorComponent, Is.GreaterThan(BaselineEmission(state).maxColorComponent));
            Lifecycle("OnDisable");
            Assert.That(_source.SubscriberCount, Is.Zero);
            Assert.That(_ring.enabled, Is.False);
            Assert.That(Emission().maxColorComponent, Is.Zero);
            ++state.Impacts;
            _source.Publish(state);
            Assert.That(Emission().maxColorComponent, Is.Zero);
            Lifecycle("OnEnable");
            Assert.That(_source.SubscriberCount, Is.EqualTo(1));
            AssertBaseline(state);
        }

        [Test]
        public void EpochChangeCancelsPendingPulseAndAdoptsCurrentPhase()
        {
            var state = new NexusSnapshot { Epoch = 1, Phase = NexusPhase.F1 };
            _source.Publish(state);
            Lifecycle("OnEnable");
            ++state.Impacts;
            _source.Publish(state);
            ++state.Epoch;
            state.Phase = NexusPhase.F2;
            ++state.Impacts;
            _source.Publish(state);
            AssertBaseline(state);
            state.Phase = NexusPhase.Stopped;
            _source.Publish(state);
            NexusAmbientRulesTests.AssertColor(Color.black, Emission());
            Assert.That(_ring.enabled, Is.False);
        }

        [Test]
        public void DisableRestoresOriginalPropertyBlock()
        {
            Color original = new Color(.1f, .2f, .3f);
            int otherId = Shader.PropertyToID("_AmbientTestOther");
            _block.SetColor("_BaseColor", original);
            _block.SetFloat(otherId, .7f);
            _renderer.SetPropertyBlock(_block);
            _source.Publish(new NexusSnapshot { Phase = NexusPhase.F1 });
            Lifecycle("OnEnable");
            _renderer.GetPropertyBlock(_block);
            Assert.That(_block.GetFloat(otherId), Is.EqualTo(.7f));
            Lifecycle("OnDisable");
            _renderer.GetPropertyBlock(_block);
            NexusAmbientRulesTests.AssertColor(original, _block.GetColor("_BaseColor"));
            Assert.That(_block.GetFloat(otherId), Is.EqualTo(.7f));
        }

        private void SetField(string name, object value)
            => typeof(NexusAmbientView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_view, value);

        // EditMode no ejecuta el Player loop: invocamos los callbacks sobre un objeto inactivo.
        private void Lifecycle(string name)
            => typeof(NexusAmbientView).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_view, null);

        private Color Emission()
        { _renderer.GetPropertyBlock(_block); return _block.GetColor("_EmissionColor"); }

        private static Color BaselineEmission(NexusSnapshot state)
        {
            NexusAmbientRules.Evaluate(state, Time.unscaledTime, float.PositiveInfinity, out _, out Color emission);
            return emission;
        }

        private void AssertBaseline(NexusSnapshot state)
            => NexusAmbientRulesTests.AssertColor(BaselineEmission(state), Emission());
    }

    public sealed class NexusAmbientFakeSource : MonoBehaviour, INexusStateSource
    {
        private Action<NexusSnapshot> _changed;
        public bool HasSnapshot { get; private set; }
        public NexusSnapshot Snapshot { get; private set; }
        public int SubscriberCount { get; private set; }
        public event Action<NexusSnapshot> SnapshotChanged
        {
            add { _changed += value; ++SubscriberCount; }
            remove { _changed -= value; --SubscriberCount; }
        }
        public void Publish(NexusSnapshot state)
        { Snapshot = state; HasSnapshot = true; _changed?.Invoke(state); }
    }
}
