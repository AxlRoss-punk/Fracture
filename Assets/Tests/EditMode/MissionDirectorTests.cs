using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class MissionDirectorTests
    {
        private GameObject _root;
        private MissionData _data;
        private MissionDirector _director;
        private Stabilizer _first, _second;
        private ExitGate _gate;
        private BoxCollider _barrier;
        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Misión de prueba");
            _data = ScriptableObject.CreateInstance<MissionData>();
            Set(_data, "_holdDuration", 0f);
            _first = CreateStabilizer(1);
            _second = CreateStabilizer(2);
            var exit = new GameObject("Salida");
            exit.transform.SetParent(_root.transform);
            _barrier = exit.AddComponent<BoxCollider>();
            _gate = exit.AddComponent<ExitGate>();
            Set(_gate, "_barrier", _barrier);
            Set(_gate, "_renderer", exit.AddComponent<MeshRenderer>());
            _director = _root.AddComponent<MissionDirector>();
            Set(_director, "_data", _data);
            Set(_director, "_stabilizers", new[] { _first, _second });
            Set(_director, "_exit", _gate);
        }

        private Stabilizer CreateStabilizer(ulong id)
        {
            var go = new GameObject("Estabilizador " + id);
            go.transform.SetParent(_root.transform);
            var stabilizer = go.AddComponent<Stabilizer>();
            Set(stabilizer, "_objectiveId", new ObjectiveId(id));
            Set(stabilizer, "_renderer", go.AddComponent<MeshRenderer>());
            return stabilizer;
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }

        [Test]
        public void SubscribeReceivesInitialSnapshotAndExitOpensOnlyAfterBoth()
        {
            _director.Initialize();
            int snapshots = 0, objectives = 0;
            MissionSnapshot latest = default;
            Action<MissionSnapshot> listener = snapshot => { ++snapshots; latest = snapshot; };
            _director.Subscribe(listener);
            _director.ObjectiveStateChanged += _ => ++objectives;
            Assert.That(snapshots, Is.EqualTo(1));
            Assert.That(latest.Revision, Is.Zero);
            Assert.That(latest.ActivatedCount, Is.Zero);
            Assert.That(_barrier.enabled, Is.True);
            var interaction = new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(0, 0.02f, 0), true);
            _first.TryInteract(interaction);
            Assert.That(_gate.IsOpen, Is.False);
            _second.TryInteract(interaction);
            Assert.That(_gate.IsOpen, Is.True);
            Assert.That(_barrier.enabled, Is.False);
            Assert.That(snapshots, Is.EqualTo(3));
            Assert.That(objectives, Is.EqualTo(2));
            _director.Initialize(); // No reconstruye la sesión al volver a enlazar.
            Assert.That(_director.Snapshot.ActivatedCount, Is.EqualTo(2));
            _director.Unsubscribe(listener);
        }

        [TestCase(0UL)]
        [TestCase(1UL)]
        [TestCase(99UL)]
        public void MissingRepeatedOrUnknownSceneIdsAreRejected(ulong id)
        {
            Set(_second, "_objectiveId", new ObjectiveId(id));
            Assert.That(_director.IsConfigured, Is.False);
            Assert.Throws<InvalidOperationException>(() => _director.Initialize());
        }

        [Test]
        public void InitialAndActivatedColorsUsePropertyBlocks()
        {
            _director.Initialize();
            var block = new MaterialPropertyBlock();
            _first.GetComponent<Renderer>().GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.red));
            _first.TryInteract(new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(0, 0.02f, 0), true));
            _first.GetComponent<Renderer>().GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.green));
        }
    }
}
