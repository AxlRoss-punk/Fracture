using System.Collections.Generic;
using System.Reflection;
using Fracture.AI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelSensorTests
    {
        private readonly List<Object> _created = new List<Object>();
        private static readonly Vector3 Origin = new Vector3(1234f, 2345f, 3456f);
        private SentinelData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<SentinelData>();
            _created.Add(_data);
            SetField("_occluderMask", (LayerMask)(1 << 0));
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; --i)
                if (_created[i]) Object.DestroyImmediate(_created[i]);
            _created.Clear();
            UnityEngine.Physics.SyncTransforms();
        }

        private Transform Target(Vector3 offset)
        {
            var go = new GameObject("Objetivo de visión");
            _created.Add(go);
            go.transform.position = Origin + offset;
            return go.transform;
        }

        private BoxCollider Wall(Vector3 offset, Vector3 size, int layer = 0, bool trigger = false)
        {
            Transform wall = Target(offset);
            wall.gameObject.layer = layer;
            BoxCollider collider = wall.gameObject.AddComponent<BoxCollider>();
            collider.size = size;
            collider.isTrigger = trigger;
            return collider;
        }

        private void SetField(string name, object value)
            => typeof(SentinelData).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, value);

        private SentinelPerception Sense(params Transform[] targets)
        {
            UnityEngine.Physics.SyncTransforms();
            return SentinelSensor.Sense(Origin, Vector3.forward, targets, _data);
        }

        [Test]
        public void UnavailablePlayerIsIgnoredAndAnotherPlayerCanBeDetected()
        {
            Transform first = Target(new Vector3(0, 0, 1));
            Transform second = Target(new Vector3(0, 0, 2));
            var unavailable = new HashSet<Transform> { first };
            UnityEngine.Physics.SyncTransforms();
            Assert.That(SentinelSensor.Sense(Origin, Vector3.forward, new[] { first, second }, _data, unavailable).VisibleTarget, Is.EqualTo(1));
            unavailable.Remove(first);
            Assert.That(SentinelSensor.Sense(Origin, Vector3.forward, new[] { first, second }, _data, unavailable).VisibleTarget, Is.Zero);
        }

        [Test]
        public void CatchLineOfSightUsesOcclusionMaskAndIgnoresTriggers()
        {
            Vector3 eye = Origin + Vector3.up;
            var wall = Wall(new Vector3(0, 1, 0.5f), new Vector3(2, 2, 0.1f));
            UnityEngine.Physics.SyncTransforms();
            Assert.That(SentinelSensor.Clear(eye, eye + Vector3.forward, _data.OccluderMask), Is.False);
            wall.isTrigger = true;
            UnityEngine.Physics.SyncTransforms();
            Assert.That(SentinelSensor.Clear(eye, eye + Vector3.forward, _data.OccluderMask), Is.True);
        }

        [Test]
        public void InRangeAndFieldOfViewIsVisible()
        {
            Transform target = Target(new Vector3(3f, 0f, 6f));
            SentinelPerception result = Sense(target);
            Assert.That(result.VisibleTarget, Is.Zero);
            Assert.That(result.TargetPosition, Is.EqualTo(target.position));
            Assert.That(result.InProximity, Is.False);
        }

        [Test]
        public void FieldOfViewUsesHalfOfConfiguredTotalAngle()
        {
            Transform target = Target(new Vector3(5f, 0f, 5f));
            Assert.That(Sense(target).VisibleTarget, Is.Zero, "45 grados están dentro de la mitad de 110");
            target.position = Origin + new Vector3(5f, 0f, 0f);
            Assert.That(Sense(target).VisibleTarget, Is.EqualTo(-1), "90 grados están fuera del cono");
        }

        [Test]
        public void OutsideFieldOfViewIsHiddenExceptInProximity()
        {
            Transform target = Target(Vector3.back * 5f);
            Assert.That(Sense(target).VisibleTarget, Is.EqualTo(-1));
            target.position = Origin + Vector3.back * _data.ProximityRadius;
            SentinelPerception result = Sense(target);
            Assert.That(result.VisibleTarget, Is.Zero);
            Assert.That(result.InProximity, Is.True);
        }

        [TestCase(5f)]
        [TestCase(2f)]
        public void OccludingWallBlocksVisionIncludingProximity(float distance)
        {
            Transform target = Target(Vector3.forward * distance);
            Wall(new Vector3(0f, 1.3f, distance * 0.5f), new Vector3(3f, 4f, 0.2f));
            Assert.That(Sense(target).VisibleTarget, Is.EqualTo(-1));
        }

        [Test]
        public void WallOutsideMaskDoesNotOcclude()
        {
            Transform target = Target(Vector3.forward * 5f);
            Wall(new Vector3(0f, 1.3f, 2f), new Vector3(3f, 4f, 0.2f), layer: 2);
            Assert.That(Sense(target).VisibleTarget, Is.Zero);
        }

        [Test]
        public void TriggerDoesNotOccludeEvenIfGlobalQueriesHitTriggers()
        {
            bool original = UnityEngine.Physics.queriesHitTriggers;
            try
            {
                UnityEngine.Physics.queriesHitTriggers = true;
                Transform target = Target(Vector3.forward * 5f);
                Wall(new Vector3(0f, 1.3f, 2f), new Vector3(3f, 4f, 0.2f), trigger: true);
                Assert.That(Sense(target).VisibleTarget, Is.Zero);
            }
            finally { UnityEngine.Physics.queriesHitTriggers = original; }
        }

        [Test]
        public void BeyondHorizontalRangeIsHiddenAndRangeBoundaryIsVisible()
        {
            Transform target = Target(Vector3.forward * (_data.DetectionRange + 0.1f));
            Assert.That(Sense(target).VisibleTarget, Is.EqualTo(-1));
            target.position = Origin + Vector3.forward * _data.DetectionRange + Vector3.up * 5f;
            Assert.That(Sense(target).VisibleTarget, Is.Zero);
        }

        [Test]
        public void ChoosesNearestVisibleTargetRegardlessOfArrayOrder()
        {
            Transform far = Target(Vector3.forward * 8f);
            Transform near = Target(Vector3.forward * 4f);
            Assert.That(Sense(far, near).VisibleTarget, Is.EqualTo(1));
            Assert.That(Sense(near, far).VisibleTarget, Is.Zero);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EitherUnoccludedAimPointSuffices(bool blockUpper)
        {
            Transform target = Target(Vector3.forward * 6f);
            // A mitad del rayo, las alturas de los dos puntos son 1,20 y 1,55 m.
            BoxCollider wall = Wall(new Vector3(0f, blockUpper ? 1.55f : 1.2f, 3f),
                new Vector3(2f, 0.15f, 0.1f));
            Assert.That(Sense(target).VisibleTarget, Is.Zero);
            wall.size = new Vector3(2f, 3f, 0.1f);
            Assert.That(Sense(target).VisibleTarget, Is.EqualTo(-1));
        }

        [Test]
        public void WallBehindTargetDoesNotOcclude()
        {
            Transform target = Target(Vector3.forward * 5f);
            Wall(new Vector3(0f, 1.3f, 7f), new Vector3(3f, 4f, 0.2f));
            Assert.That(Sense(target).VisibleTarget, Is.Zero);
        }

        [Test]
        public void FullCircleIncludesTargetsBehindAndForwardIsProjectedHorizontally()
        {
            SetField("_fieldOfViewDegrees", 360f);
            Assert.That(Sense(Target(Vector3.back * 5f)).VisibleTarget, Is.Zero);
            SetField("_fieldOfViewDegrees", 110f);
            Transform front = Target(Vector3.forward * 5f);
            Assert.That(SentinelSensor.Sense(Origin, new Vector3(0f, 20f, 1f), new[] { front }, _data).VisibleTarget,
                Is.Zero);
        }

        [Test]
        public void MissingInactiveAndOccludedTargetsDoNotHideVisibleAlternative()
        {
            Transform inactive = Target(Vector3.forward);
            inactive.gameObject.SetActive(false);
            Transform blocked = Target(Vector3.forward * 4f);
            Transform visible = Target(new Vector3(4f, 0f, 5f));
            Wall(new Vector3(0f, 1.3f, 2f), new Vector3(0.5f, 4f, 0.2f));
            Assert.That(Sense(null, inactive, blocked, visible).VisibleTarget, Is.EqualTo(3));
            Assert.That(Sense().VisibleTarget, Is.EqualTo(-1));
        }
    }
}
