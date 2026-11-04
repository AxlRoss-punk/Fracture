using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class InteractionWorldTests
    {
        private GameObject _root;
        private RaycastInteractionWorld _world;
        private Stabilizer _target;
        private static readonly Vector3 Origin = new Vector3(10000, 10000, 10000);
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Prueba de rayos F2-04");
            _world = _root.AddComponent<RaycastInteractionWorld>();
            Set(_world, "_occlusionMask", (LayerMask)(1 << 31));
            var terminal = new GameObject("Terminal padre");
            terminal.transform.SetParent(_root.transform);
            _target = terminal.AddComponent<Stabilizer>();
            Set(_target, "_objectiveId", new ObjectiveId(1));
            // Centro a 3 m, superficie frontal a 2,5 m: la distancia al pivote daría un falso rechazo.
            var surface = new GameObject("Superficie hija");
            surface.transform.SetParent(terminal.transform);
            surface.layer = 31;
            surface.transform.position = Origin + Vector3.forward * 3f;
            surface.AddComponent<BoxCollider>();
            UnityEngine.Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [Test]
        public void ParentInteractableAtExactSurfaceRangeIsFound()
        {
            InteractionQueryResult hit = _world.Query(new InteractionQuery(Origin, Vector3.forward, 2.5f));
            Assert.That(hit.Reason, Is.EqualTo(InteractionQueryReason.Valid));
            Assert.That(hit.Target, Is.SameAs(_target));
            Assert.That(hit.Distance, Is.EqualTo(2.5f).Within(0.0001f));
        }

        [Test]
        public void BeyondRangeIsDistinguishedFromEmptyRay()
        {
            Assert.That(_world.Query(new InteractionQuery(Origin, Vector3.forward, 2.49f)).Reason,
                Is.EqualTo(InteractionQueryReason.OutOfRange));
            Assert.That(_world.Query(new InteractionQuery(Origin, Vector3.back, 2.5f)).Reason,
                Is.EqualTo(InteractionQueryReason.NoTarget));
        }

        [TestCase("Pared")]
        [TestCase("Caja recuperada")]
        [TestCase("Centinela neutralizado")]
        public void AnyForegroundSolidBlocksAndCannotActivate(string objectName)
        {
            var blocker = new GameObject(objectName);
            blocker.transform.SetParent(_root.transform);
            blocker.layer = 31;
            blocker.transform.position = Origin + Vector3.forward;
            blocker.AddComponent<BoxCollider>();
            UnityEngine.Physics.SyncTransforms();
            InteractionQueryResult result = _world.Query(new InteractionQuery(Origin, Vector3.forward, 2.5f));
            Assert.That(result.Reason, Is.EqualTo(InteractionQueryReason.Blocked));
            Assert.That(result.Target, Is.Null);
        }

        [Test]
        public void TriggersAreIgnoredButDisabledInteractableIsBlocked()
        {
            var trigger = new GameObject("Volumen no sólido");
            trigger.transform.SetParent(_root.transform);
            trigger.layer = 31;
            trigger.transform.position = Origin + Vector3.forward;
            trigger.AddComponent<BoxCollider>().isTrigger = true;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(_world.Query(new InteractionQuery(Origin, Vector3.forward, 2.5f)).IsValid, Is.True);
            _target.enabled = false;
            Assert.That(_world.Query(new InteractionQuery(Origin, Vector3.forward, 2.5f)).Reason,
                Is.EqualTo(InteractionQueryReason.Blocked));
        }

        [Test]
        public void EmptyMaskIsNotConfigured()
        {
            Set(_world, "_occlusionMask", (LayerMask)0);
            Assert.That(_world.IsConfigured, Is.False);
            Assert.That(_world.Query(new InteractionQuery(Origin, Vector3.forward, 2.5f)).IsValid, Is.False);
        }
    }
}
