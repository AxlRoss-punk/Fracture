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
            MissionTestObjects.ConfigureCompletion(_director, _root.transform);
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

        private Behaviour CreateNavigationBlocker()
        {
            var go = new GameObject("Bloqueador de navegación");
            go.transform.SetParent(_root.transform);
            Behaviour blocker = go.AddComponent<Light>();
            Set(_gate, "_navigationBlocker", blocker);
            return blocker;
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }

        [TestCase(false)]
        [TestCase(true)]
        public void SubscribeReceivesInitialSnapshotAndExitOpensOnlyAfterBoth(bool withNavigationBlocker)
        {
            Behaviour blocker = withNavigationBlocker ? CreateNavigationBlocker() : null;
            if (blocker) blocker.enabled = false;
            Assert.That(_gate.IsConfigured, Is.True);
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
            if (blocker) Assert.That(blocker.enabled, Is.True);
            var interaction = new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(0, 0.02f, 0), true);
            _first.TryInteract(interaction);
            Assert.That(_gate.IsOpen, Is.False);
            if (blocker) Assert.That(blocker.enabled, Is.True);
            _second.TryInteract(interaction);
            Assert.That(_gate.IsOpen, Is.True);
            Assert.That(_barrier.enabled, Is.False);
            if (blocker) Assert.That(blocker.enabled, Is.False);
            Assert.That(snapshots, Is.EqualTo(3));
            Assert.That(objectives, Is.EqualTo(2));
            _director.Initialize(); // No reconstruye la sesión al volver a enlazar.
            Assert.That(_director.Snapshot.ActivatedCount, Is.EqualTo(2));
            _director.Unsubscribe(listener);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GateCanCloseAndReopenWithOrWithoutNavigationBlocker(bool withNavigationBlocker)
        {
            Behaviour blocker = withNavigationBlocker ? CreateNavigationBlocker() : null;
            _gate.SetOpen(true);
            _gate.SetOpen(false);
            Assert.That(_gate.IsOpen, Is.False);
            Assert.That(_barrier.enabled, Is.True);
            if (blocker) Assert.That(blocker.enabled, Is.True);

            _gate.SetOpen(true);
            Assert.That(_gate.IsOpen, Is.True);
            Assert.That(_barrier.enabled, Is.False);
            if (blocker) Assert.That(blocker.enabled, Is.False);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NavigationBlockerUpdatesEvenWithoutRenderer(bool open)
        {
            Behaviour blocker = CreateNavigationBlocker();
            blocker.enabled = open;
            _barrier.enabled = open;
            Set(_gate, "_renderer", null);

            _gate.SetOpen(open);

            Assert.That(_gate.IsOpen, Is.EqualTo(open));
            Assert.That(_barrier.enabled, Is.EqualTo(!open));
            Assert.That(blocker.enabled, Is.EqualTo(!open));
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

        [Test]
        public void PlayerAlreadyInsideExitWinsAfterActivationAndCompletionIsTerminal()
        {
            _director.Initialize();
            var player = new PlayerId(1);
            _director.RegisterPlayer(player);
            int events = 0;
            _director.MissionCompleted += _ => ++events;
            var step = new SimulationStep(0, 0.02f, 30);
            var position = new Vector3(0, 0, 20);
            _director.EvaluatePlayer(player, PlayerLifeState.Active, position, step);
            Assert.That(_director.Snapshot.IsCompleted, Is.False);
            var interaction = new ValidatedInteraction(player, 1, step, true);
            _first.TryInteract(interaction);
            _second.TryInteract(interaction);
            _director.EvaluatePlayer(player, PlayerLifeState.Downed, position, step);
            Assert.That(_director.Snapshot.IsCompleted, Is.False);
            ulong revision = _director.Snapshot.Revision;
            _director.EvaluatePlayer(player, PlayerLifeState.Active, position, step);
            Assert.That(_director.Snapshot.IsCompleted, Is.True);
            Assert.That(_director.Snapshot.Revision, Is.EqualTo(revision + 1));
            Assert.That(_director.Snapshot.MissionTime, Is.EqualTo(30));
            _director.EndStep(new SimulationStep(1, 0.02f, 100));
            _director.EvaluatePlayer(player, PlayerLifeState.Active, position, new SimulationStep(1, 0.02f, 100));
            Assert.That(events, Is.EqualTo(1));
            Assert.That(_director.Snapshot.MissionTime, Is.EqualTo(30));
            Assert.That(_director.Snapshot.ActivatedCount, Is.EqualTo(2));
        }

        [TestCase("missingCheckpoints"), TestCase("missingExitVolume"), TestCase("exitNotTrigger")]
        [TestCase("inactiveCheckpoint"), TestCase("disabledCheckpoint"), TestCase("missingPoses")]
        public void CompletionConfigurationIsValidatedBeforeInitialization(string invalid)
        {
            Checkpoint[] checkpoints = MissionTestObjects.ConfigureCompletion(_director, _root.transform);
            switch (invalid)
            {
                case "missingCheckpoints": Set(_director, "_checkpoints", new Checkpoint[0]); break;
                case "missingExitVolume": Set(_director, "_exitVolume", null); break;
                case "exitNotTrigger":
                    ((BoxCollider)typeof(MissionDirector).GetField("_exitVolume", BindingFlags.NonPublic | BindingFlags.Instance)
                        .GetValue(_director)).isTrigger = false; break;
                case "inactiveCheckpoint": checkpoints[0].gameObject.SetActive(false); break;
                case "disabledCheckpoint": checkpoints[0].enabled = false; break;
                case "missingPoses": MissionTestObjects.Set(checkpoints[0], "_poses", new Transform[0]); break;
            }
            Assert.That(_director.IsConfigured, Is.False);
            Assert.Throws<InvalidOperationException>(() => _director.Initialize());
        }

        [Test]
        public void RestartMissionResetsObjectivesAndClosesTheExitKeepingPlayers()
        {
            _director.Initialize();
            _director.RegisterPlayer(new PlayerId(1));
            var interaction = new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(0, 0.02f, 0), true);
            _first.TryInteract(interaction);
            _second.TryInteract(interaction);
            Assert.That(_gate.IsOpen, Is.True);
            int snapshots = 0;
            _director.SnapshotChanged += _ => ++snapshots;

            _director.RestartMission();

            Assert.That(_director.IsInitialized, Is.True);
            Assert.That(_director.Snapshot.ActivatedCount, Is.Zero);
            Assert.That(_director.Snapshot.IsCompleted, Is.False);
            Assert.That(_gate.IsOpen, Is.False);
            Assert.That(_barrier.enabled, Is.True);
            Assert.That(snapshots, Is.GreaterThan(0));
            Assert.That(_director.GetCheckpoint(new PlayerId(1)).IsValid, Is.True); // jugador conservado, en el checkpoint inicial
            // Se puede volver a jugar: la activación vuelve a contar.
            _first.TryInteract(new ValidatedInteraction(new PlayerId(1), 1, new SimulationStep(0, 0.02f, 0), true));
            Assert.That(_director.Snapshot.First.IsActivated || _director.Snapshot.Second.IsActivated, Is.True);
        }

        [Test]
        public void RestartMissionBeforeInitializeThrows()
            => Assert.Throws<InvalidOperationException>(() => _director.RestartMission());
    }
}
