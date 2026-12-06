using System;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    /// <summary>D-062: regla pura de emboscada (compartida Offline/host) y su efecto sobre el Centinela.</summary>
    public sealed class AmbushRulesTests
    {
        private const ulong Part = 1003, Other = 1001;
        private static WeaponInventorySnapshot Inventory(WeaponPartState part, WeaponPartState other = WeaponPartState.Available,
            ulong revision = 1)
            => new WeaponInventorySnapshot(revision, InstalledWeapons.None, new[]
            { new WeaponPartSnapshot(Other, 1, other), new WeaponPartSnapshot(Part, 1, part) });
        private static SimulationStep Step(ulong tick, float delta = .02f) => new SimulationStep(tick, delta, tick * (double)delta);

        [TestCase(WeaponPartState.Available, false), TestCase(WeaponPartState.Collected, true),
         TestCase(WeaponPartState.ReservedForGrenade, true), TestCase(WeaponPartState.Installed, true)]
        public void AwakeWheneverThePartIsNotAvailable(WeaponPartState state, bool awake)
        {
            Assert.That(AmbushRules.IsAwake(Inventory(state), Part), Is.EqualTo(awake));
            Assert.That(AmbushRules.IsAwake(Inventory(WeaponPartState.Available, state), Part), Is.False, "Otra parte no despierta");
            Assert.That(AmbushRules.IsAwake(Inventory(state), 2001), Is.False, "Parte ausente: dormido");
            Assert.That(AmbushRules.IsAwake(null, Part), Is.False);
        }

        [Test]
        public void PulseOnlyOnEffectiveTransitionWithinTheSameEpoch()
        {
            var rules = new AmbushRules(new[] { Part });
            var pulses = new bool[1];
            Assert.That(rules.IsAwake(0), Is.False, "Antes de la primera foto, dormido");
            Assert.That(rules.Observe(Inventory(WeaponPartState.Available), 1, pulses), Is.Zero);
            Assert.That(rules.IsAwake(0), Is.False);
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected, revision: 2), 1, pulses), Is.EqualTo(1));
            Assert.That(pulses[0], Is.True); Assert.That(rules.IsAwake(0), Is.True);
            // Repetir, reservar, instalar o recoger otra parte no vuelve a pulsar ni duerme.
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected, revision: 2), 1, pulses), Is.Zero);
            Assert.That(pulses[0], Is.False);
            Assert.That(rules.Observe(Inventory(WeaponPartState.ReservedForGrenade, revision: 3), 1, pulses), Is.Zero);
            Assert.That(rules.Observe(Inventory(WeaponPartState.Installed, WeaponPartState.Collected, 4), 1, pulses), Is.Zero);
            Assert.That(rules.IsAwake(0), Is.True);
        }

        [Test]
        public void RestoreFullRestartAndLateJoinDeriveWithoutPulse()
        {
            var rules = new AmbushRules(new[] { Part });
            var pulses = new bool[1];
            // Entrada tardía o carga: la primera foto ya recogida despierta sin pulso.
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected), 4, pulses), Is.Zero);
            Assert.That(rules.IsAwake(0), Is.True);
            // Restaurar a una estación previa (época nueva) vuelve a dormirlo.
            Assert.That(rules.Observe(Inventory(WeaponPartState.Available), 5, pulses), Is.Zero);
            Assert.That(rules.IsAwake(0), Is.False);
            // Una época nueva con la parte ya recogida (restaurar o R) tampoco pulsa.
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected), 6, pulses), Is.Zero);
            Assert.That(rules.IsAwake(0), Is.True);
            // Cambio de fuente/autoridad: la siguiente foto es inicial.
            Assert.That(rules.Observe(Inventory(WeaponPartState.Available), 6, pulses), Is.Zero);
            rules.Reset();
            Assert.That(rules.IsAwake(0), Is.False);
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected), 6, pulses), Is.Zero);
            Assert.That(rules.IsAwake(0), Is.True);
            // Época 0 nunca se considera continua.
            rules.Reset();
            rules.Observe(Inventory(WeaponPartState.Available), 0, pulses);
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected), 0, pulses), Is.Zero);
        }

        [Test]
        public void TwoRobotsMayShareAPartAndOtherPartsDoNotWakeThem()
        {
            var rules = new AmbushRules(new[] { Part, Part, Other });
            var pulses = new bool[3];
            rules.Observe(Inventory(WeaponPartState.Available), 1, pulses);
            Assert.That(rules.Observe(Inventory(WeaponPartState.Collected), 1, pulses), Is.EqualTo(2));
            Assert.That(pulses, Is.EqualTo(new[] { true, true, false }));
            Assert.That(rules.IsAwake(2), Is.False);
        }

        [Test]
        public void InvalidConfigurationIsRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new AmbushRules(null));
            Assert.Throws<ArgumentException>(() => new AmbushRules(new ulong[] { Part, 0 }));
            var rules = new AmbushRules(new[] { Part, Other });
            Assert.Throws<ArgumentException>(() => rules.Observe(Inventory(WeaponPartState.Available), 1, new bool[1]));
            Assert.Throws<ArgumentNullException>(() => rules.Observe(null, 1, new bool[2]));
        }

        [Test]
        public void CatchGraceBlocksExactlyOneSecondOfTicks()
        {
            Assert.That(AmbushRules.CatchGraceSeconds, Is.EqualTo(1f));
            ulong until = AmbushRules.GraceUntilTick(10, .02f, AmbushRules.CatchGraceSeconds);
            Assert.That(until, Is.EqualTo(60ul));
            Assert.That(AmbushRules.BlocksCatch(10, until), Is.True);
            Assert.That(AmbushRules.BlocksCatch(59, until), Is.True);
            Assert.That(AmbushRules.BlocksCatch(60, until), Is.False);
            Assert.That(AmbushRules.GraceUntilTick(10, 1f / 60f, 1f), Is.EqualTo(70ul), "Sin error de coma flotante");
            Assert.That(AmbushRules.GraceUntilTick(10, 0f, 1f), Is.EqualTo(10ul));
            Assert.That(AmbushRules.BlocksCatch(10, AmbushRules.GraceUntilTick(10, 0f, 1f)), Is.False);
            Assert.That(AmbushRules.BlocksCatch(0, 0), Is.False, "Sin emboscada no hay gracia");
        }

        [Test]
        public void NexusDefenceEdgeWarnsOnlyOnActivationWithinTheSameEpoch()
        {
            var edge = new AmbushEdge();
            Assert.That(edge.Observe(1, true), Is.False, "Entrada tardía con S2 ya activo");
            Assert.That(edge.Observe(2, false), Is.False);
            Assert.That(edge.Observe(2, true), Is.True);
            Assert.That(edge.Observe(2, true), Is.False);
            Assert.That(edge.Observe(3, true), Is.False, "Restaurar o R no repite el aviso");
            edge.Reset();
            Assert.That(edge.Observe(3, false), Is.False);
            Assert.That(edge.Observe(3, true), Is.True);
        }

        [Test]
        public void DormantVisorIsDimPatrolBlueNeverNeutralizedBlackAndWakingRestoresStateColour()
        {
            SentinelVisorPresentation.Resolve(SentinelState.Patrol, false, out var patrol, out var patrolGlow);
            SentinelVisorPresentation.Resolve(SentinelState.Patrol, true, out var dormant, out var dormantGlow);
            SentinelVisorPresentation.Resolve(SentinelState.Neutralized, false, out var dead, out var deadGlow);
            SentinelVisorPresentation.Resolve(SentinelState.Neutralized, true, out var deadDormant, out var deadDormantGlow);
            // Tenue: más oscuro que patrulla, con brillo > 0 y el mismo tono azul (no gris).
            Assert.That(dormant.maxColorComponent, Is.LessThan(patrol.maxColorComponent));
            Assert.That(dormantGlow.maxColorComponent, Is.GreaterThan(0f).And.LessThan(patrolGlow.maxColorComponent));
            Assert.That(dormant.b, Is.GreaterThan(dormant.r * 2f), "Azul, distinto del gris neutralizado");
            Assert.That(dormant, Is.Not.EqualTo(dead)); Assert.That(dormantGlow, Is.Not.EqualTo(deadGlow));
            // Neutralizado prevalece sobre dormido.
            Assert.That(deadDormant, Is.EqualTo(dead)); Assert.That(deadDormantGlow, Is.EqualTo(Color.black));
            // Al despertar vuelve el color de su estado (búsqueda del pulso, persecución).
            SentinelVisorPresentation.Resolve(SentinelState.Search, false, out var search, out _);
            SentinelVisorPresentation.Resolve(SentinelState.Chase, false, out var chase, out var chaseGlow);
            Assert.That(search, Is.EqualTo(new Color(1f, 0.65f, 0.1f)));
            Assert.That(chase, Is.EqualTo(new Color(1f, 0.15f, 0.1f)));
            Assert.That(chaseGlow, Is.EqualTo(chase * 2f));
            Assert.That(patrol, Is.EqualTo(new Color(0.2f, 0.8f, 1f)), "Sin cambio para los Centinelas comunes");
        }

        [Test]
        public void AlertPulseWithoutStabilizerLastsItsProfileAndRespectsDisabledProfile()
        {
            var settings = new SentinelAlertSettings(true, 6, 7, 10, 6, 1.15f, 1.10f);
            var rules = new SentinelAlertRules(settings, Array.Empty<ObjectiveId>());
            Assert.That(rules.TryPulseAt(Step(10)), Is.True);
            Assert.That(rules.IsAlert, Is.True);
            Assert.That(rules.PulseExpiresTick, Is.EqualTo(310ul));
            rules.Step(Vector3.zero, Array.Empty<SentinelAlertSource>(), Step(309));
            Assert.That(rules.IsAlert, Is.True);
            rules.Step(Vector3.zero, Array.Empty<SentinelAlertSource>(), Step(310));
            Assert.That(rules.IsAlert, Is.False);
            Assert.That(rules.TryPulseAt(Step(5)), Is.False, "Nunca hacia atrás");
            var disabled = new SentinelAlertRules(new SentinelAlertSettings(false, 6, 7, 10, 6, 1.15f, 1.10f),
                Array.Empty<ObjectiveId>());
            Assert.That(disabled.TryPulseAt(Step(10)), Is.False);
            Assert.That(disabled.IsAlert, Is.False);
        }
    }

    /// <summary>D-062 sobre un SentinelController real, sin escenas ni assets (mismo montaje que D-059).</summary>
    public sealed class AmbushSentinelTests
    {
        private GameObject _root;
        private SentinelData _data;
        private SentinelController _controller;
        private SentinelBrain _brain;
        private static void Field(object target, string name, object value) => SentinelAlertRulesTests.Field(target, name, value);
        private static SimulationStep Step(ulong tick) => new SimulationStep(tick, .02f, tick * .02d);

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("D062 ambush"); _root.transform.position = Vector3.one * 10000;
            _data = ScriptableObject.CreateInstance<SentinelData>();
            Field(_data, "_occluderMask", (LayerMask)1); Field(_data, "_alertEnabled", true);
            var actor = new GameObject("Sentinel"); actor.transform.SetParent(_root.transform, false); actor.SetActive(false);
            var agent = actor.AddComponent<NavMeshAgent>(); agent.enabled = false;
            var body = actor.AddComponent<Rigidbody>(); body.isKinematic = true;
            _controller = actor.AddComponent<SentinelController>();
            Field(_controller, "_data", _data); Field(_controller, "_entityId", 20ul);
            Field(_controller, "_patrolPoints", new[] { _root.transform });
            Field(_controller, "_agent", agent); Field(_controller, "_body", body);
            Field(_controller, "_colliders", Array.Empty<Collider>());
            actor.SetActive(true);
            _brain = new SentinelBrain(_data, new[] { _root.transform.position + Vector3.left * 10 });
            Field(_controller, "_brain", _brain);
            // Robot de emboscada: sin estabilizadores vigilados, dormido desde el inicio.
            Assert.That(_controller.ConfigureAlertStabilizers(Array.Empty<MonoBehaviour>()), Is.True);
            _controller.ConfigureAmbushSlot();
            _controller.SetEncounterActive(false);
            _controller.ObserveAlertSnapshot(new MissionObjectives(new ObjectiveId(1), new ObjectiveId(2), .06f).Snapshot);
        }

        [TearDown]
        public void TearDown() { Object.DestroyImmediate(_root); Object.DestroyImmediate(_data); }

        [Test]
        public void WakeActivatesPulsesInvestigatesThePartAndGrantsOneSecondWithoutCapture()
        {
            Assert.That(_controller.EncounterActive, Is.False);
            Assert.That(_controller.IsAlert, Is.False);
            Vector3 part = _root.transform.position + Vector3.forward * 5;
            Assert.That(_controller.WakeForAmbush(part, Step(10)), Is.True);
            Assert.That(_controller.EncounterActive, Is.True);
            Assert.That(_controller.IsAlert, Is.True, "Pulso D-059 sin estabilizador");
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Search));
            Assert.That(_brain.Destination, Is.EqualTo(part));
            _controller.Simulate(Step(10));
            Assert.That(_controller.AmbushCatchGraceActive, Is.True);
            Assert.That(_controller.CanCatchTarget(_root.transform, _root.transform.position), Is.False);
            _controller.Simulate(Step(59));
            Assert.That(_controller.AmbushCatchGraceActive, Is.True);
            _controller.Simulate(Step(60));
            Assert.That(_controller.AmbushCatchGraceActive, Is.False);
            // Dormir de nuevo (restaurar a Available) retira la gracia.
            _controller.SetEncounterActive(false);
            Assert.That(_controller.AmbushCatchGraceActive, Is.False);
        }

        [Test]
        public void DerivedAwakeWithoutPulseKeepsPatrolAndGrantsNoGrace()
        {
            _controller.SetEncounterActive(true); // Restaurar/entrar tarde con la parte ya recogida.
            Assert.That(_controller.EncounterActive, Is.True);
            Assert.That(_controller.IsAlert, Is.False);
            Assert.That(_brain.State, Is.EqualTo(SentinelState.Patrol));
            _controller.Simulate(Step(1));
            Assert.That(_controller.AmbushCatchGraceActive, Is.False);
        }

        [Test]
        public void NeutralizedStaysNeutralizedAndAsleep()
        {
            Field(_controller, "_neutralized", true);
            Assert.That(_controller.WakeForAmbush(_root.transform.position, Step(10)), Is.False);
            _controller.SetEncounterActive(true);
            Assert.That(_controller.EncounterActive, Is.False);
            Assert.That(_controller.State, Is.EqualTo(SentinelState.Neutralized));
            Assert.That(_controller.IsAlert, Is.False);
        }

        [Test]
        public void SleepingRobotCannotCaptureAndHasNoGraceBeforeWaking()
        {
            Assert.That(_controller.CanCatchTarget(_root.transform, _root.transform.position), Is.False);
            Assert.That(_controller.AmbushCatchGraceActive, Is.False);
        }
    }
}
