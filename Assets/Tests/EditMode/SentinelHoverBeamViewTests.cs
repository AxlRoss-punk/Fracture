using System.Reflection;
using Fracture.AI;
using Fracture.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelHoverBeamViewTests
    {
        private GameObject _root, _floor;
        private SentinelStatePresenter _presenter;
        private SentinelHoverBeamView _view;
        private Transform _base;
        private LineRenderer _beam, _disc;
        private Material _material;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Call(object target, string method)
            => target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);
        private GameObject Child(string name)
        { var child = new GameObject(name); child.transform.SetParent(_root.transform, false); return child; }

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Haz F5-10.g"); _root.SetActive(false);
            _root.transform.position = new Vector3(10000, 0, 10000);
            _presenter = _root.AddComponent<SentinelStatePresenter>();
            Set(_presenter, "_externalPresentation", true);
            Set(_presenter, "_visor", Child("Visor").AddComponent<MeshRenderer>());
            _base = Child("Base de esfera").transform; _base.localPosition = Vector3.up * .95f;
            _beam = Child("Haz").AddComponent<LineRenderer>(); _disc = Child("Disco").AddComponent<LineRenderer>();
            _material = new Material(Shader.Find("Sprites/Default"));
            _view = _root.AddComponent<SentinelHoverBeamView>();
            Set(_view, "_presenter", _presenter); Set(_view, "_sphereBase", _base);
            Set(_view, "_beam", _beam); Set(_view, "_disc", _disc); Set(_view, "_material", _material);
            _floor = new GameObject("Entorno firme");
            _floor.transform.position = _root.transform.position + Vector3.down * .1f;
            _floor.AddComponent<BoxCollider>().size = new Vector3(4, .2f, 4);
            _root.SetActive(true);
            Call(_presenter, "OnEnable"); Call(_view, "OnEnable");
            _presenter.SetKind(SentinelKind.Sentinel); _presenter.SetState(SentinelState.Patrol);
            Sample();
        }

        [TearDown]
        public void TearDown()
        { Object.DestroyImmediate(_root); Object.DestroyImmediate(_floor); Object.DestroyImmediate(_material); }

        private void Present() => Call(_view, "LateUpdate");
        private void Sample()
        { UnityEngine.Physics.SyncTransforms(); Set(_view, "_nextSampleFrame", Time.frameCount); Present(); }

        [Test]
        public void SupportUsesSharedMaterialHasNoShadowsAndCreatesNoCollider()
        {
            Assert.That(_beam.enabled && _disc.enabled, Is.True);
            Assert.That(_beam.sharedMaterial, Is.SameAs(_material));
            Assert.That(_disc.sharedMaterial, Is.SameAs(_material));
            Assert.That(_beam.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
            Assert.That(_disc.receiveShadows, Is.False);
            Assert.That(_root.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(_beam.GetPosition(0), Is.EqualTo(_base.position));
            Assert.That(_beam.GetPosition(1).y, Is.EqualTo(.01f).Within(.001f));
        }

        [Test]
        public void PitOrFloorOutsideMaskTurnsOffBothRenderers()
        {
            Assert.That(_beam.enabled, Is.True);
            _floor.layer = 8; Sample(); Assert.That(_beam.enabled || _disc.enabled, Is.False);
            _floor.layer = 0; _floor.transform.position += Vector3.down * 3;
            Sample(); Assert.That(_beam.enabled || _disc.enabled, Is.False);
        }

        [Test]
        public void DynamicBodyAndOwnColliderCannotServeAsSupportEvenWithWrongLayer()
        {
            _floor.AddComponent<Rigidbody>().isKinematic = true;
            Sample(); Assert.That(_beam.enabled || _disc.enabled, Is.False);
            Object.DestroyImmediate(_floor.GetComponent<Rigidbody>());
            var own = Child("Collider propio mal asignado"); own.transform.localPosition = Vector3.up * .4f;
            own.AddComponent<BoxCollider>().size = Vector3.one * .2f;
            Sample(); Assert.That(_beam.enabled || _disc.enabled, Is.False);
        }

        [Test]
        public void ProxyNeutralizationAndKindSwitchHideWithoutWaitingForNextRaycast()
        {
            Set(_view, "_nextSampleFrame", int.MaxValue);
            _presenter.SetState(SentinelState.Neutralized); Present();
            Assert.That(_beam.enabled || _disc.enabled, Is.False);
            _presenter.enabled = false; Call(_presenter, "OnDisable");
            _presenter.enabled = true; Call(_presenter, "OnEnable"); Present();
            Assert.That(_presenter.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(_beam.enabled || _disc.enabled, Is.False);
            _presenter.SetState(SentinelState.Patrol); Sample(); Assert.That(_beam.enabled, Is.True);
            _presenter.SetKind(SentinelKind.Guardian); Present();
            Assert.That(_beam.enabled || _disc.enabled, Is.False);
        }

        [Test]
        public void GroundQueryIsThrottledUntilItsScheduledFrame()
        {
            Assert.That(_beam.enabled, Is.True);
            int next = (int)typeof(SentinelHoverBeamView).GetField("_nextSampleFrame", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_view);
            Assert.That(next, Is.EqualTo(Time.frameCount + 3));
            _floor.layer = 8;
            UnityEngine.Physics.SyncTransforms(); Present();
            Assert.That(_beam.enabled, Is.True, "Reutiliza la última muestra entre consultas.");
            Sample(); Assert.That(_beam.enabled || _disc.enabled, Is.False);
        }

        [Test]
        public void DisablingOrTeleportingViewHidesOldSupport()
        {
            Set(_view, "_nextSampleFrame", int.MaxValue);
            _root.transform.position += Vector3.right * 5; Present();
            Assert.That(_beam.enabled || _disc.enabled, Is.False);
            _root.transform.position -= Vector3.right * 5; Sample(); Assert.That(_beam.enabled, Is.True);
            _view.enabled = false; Call(_view, "OnDisable"); Assert.That(_beam.enabled || _disc.enabled, Is.False);
        }
    }
}
