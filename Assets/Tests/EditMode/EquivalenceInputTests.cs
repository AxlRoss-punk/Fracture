using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.AI;
using Fracture.Physics;
using Fracture.QA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class EquivalenceInputTests
    {
        private GameObject _root;
        private PlayerInputReader _reader;
        private InputActionAsset _asset;
        private PlayerMovementData _data;
        private readonly List<InputActionReference> _references = new List<InputActionReference>();
        private CursorLockMode _cursor;
        private bool _visible;

        private sealed class Source : IScriptedPlayerInput
        {
            public int Calls;
            public PlayerInputFrame Frame;
            public PlayerInputFrame Sample(in SimulationStep step) { ++Calls; return Frame; }
        }

        private sealed class ClockSource : IScriptedPlayerInput, IScriptedInputClock
        {
            public bool UseInputTick { get; set; }
            public readonly EquivalenceInputSequence Sequence = new EquivalenceInputSequence("T4");
            public PlayerInputFrame Sample(in SimulationStep step) => Sequence.Sample(step);
        }

        private static Type Mapper => Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
        private static SimulationStep PollStep(IScriptedPlayerInput source, ulong simulation, ulong input)
            => (SimulationStep)Mapper.GetMethod("ScriptedStep").Invoke(null, new object[] { source, simulation, input, 1f / 64 });

        // CSV congelados: fix9k-tp/T4 y fix9k-tp-rep/T4-0, T4-2. Fusion recoge el lote
        // con Runner.Tick fijo antes de sus BeforeTick/FixedUpdateNetwork/AfterTick.
        [TestCase(1699UL, 1737UL, 1701UL)]
        [TestCase(1750UL, 1801UL, 1734UL)]
        [TestCase(1745UL, 1798UL, 1759UL)]
        public void TeleportHostPollBatchKeepsC3ShotAtPlannedTickBeforeRefuge(ulong frozen, ulong end, ulong placed)
        {
            var source = new ClockSource { UseInputTick = true };
            var sequence = source.Sequence;
            sequence.ResumeAt(16); // entrada de expulsar_seguro_C3
            var ready = new SimulationStep(placed - 1, 1f / 64, (placed - 1) / 64d);
            sequence.ObserveSentinelWindow(ready, false);
            sequence.ObserveSentinelWindow(ready, true);
            object mapper = Activator.CreateInstance(Mapper);
            MethodInfo map = Mapper.GetMethod("MapScriptedHeld");
            object previous = null;
            int submitted = 0, consumed = 0;
            ulong submittedTick = 0, consumedTick = 0;
            var batch = new List<(SimulationStep Step, object Input)>();
            ulong first = Math.Min(frozen, placed - 1);
            for (ulong tick = first; tick <= end + 3; ++tick)
            {
                ulong state = tick > frozen && tick <= end ? frozen : tick - 1;
                var step = PollStep(source, state, tick);
                Assert.That(step.Tick, Is.EqualTo(tick), "cada input del lote tiene identidad propia");
                var frame = source.Sample(step);
                Assert.That(source.Sample(step), Is.EqualTo(frame), "un poll repetido conserva el flanco");
                Assert.That(sequence.AbilityHeld, Is.False, "Teleport no usa el hold del continuo");
                object input = map.Invoke(mapper, new object[] { frame, true, step.Tick, 1, false });
                Assert.That(map.Invoke(mapper, new object[] { frame, true, step.Tick, 1, false }), Is.EqualTo(input));
                if (frame.AbilityPressed) { ++submitted; submittedTick = tick; }
                batch.Add((step, input));
            }
            // Ahora simular el consumo del lote: el flanco pasa por NetworkButtons.WasPressed normal.
            foreach (var poll in batch)
            {
                sequence.Clock(poll.Step);
                object buttons = poll.Input.GetType().GetField("Buttons").GetValue(poll.Input);
                if (previous == null) previous = Activator.CreateInstance(buttons.GetType());
                MethodInfo pressed = buttons.GetType().GetMethods().Single(m => m.Name == "WasPressed" && !m.IsGenericMethod);
                if ((bool)pressed.Invoke(buttons, new object[] { previous, 2 }))
                { ++consumed; consumedTick = poll.Step.Tick; }
                previous = buttons;
            }
            Assert.That(submitted, Is.EqualTo(1)); Assert.That(consumed, Is.EqualTo(1));
            Assert.That(submittedTick, Is.EqualTo(placed + 19));
            Assert.That(consumedTick, Is.EqualTo(submittedTick));
            Assert.That(consumedTick, Is.LessThan(placed + 38), "retirada existente a los 0,6 s");
        }

        [Test]
        public void InputTickClockLeavesContinuousAndHardwareSamplingOnTheirExistingClock()
        {
            var continuous = new ClockSource();
            Assert.That(PollStep(continuous, 3032, 3048).Tick, Is.EqualTo(3032));
            Assert.That(PollStep(new Source(), 3032, 3048).Tick, Is.EqualTo(3032));
            Assert.That(PollStep(null, 3032, 3048).Tick, Is.EqualTo(3032));
        }

        [Test]
        public void TeleportPollBeforePlacementAimsAtThePlannedBankAndCrateWithoutMovingThem()
        {
            var box = new GameObject("C3 pendiente de colocar");
            var sentinel = new GameObject("S1 observado");
            sentinel.SetActive(false);
            var pivot = new GameObject("Ojos");
            try
            {
                _root.transform.position = new Vector3(-2, 0, 3);
                pivot.transform.SetParent(_root.transform, false);
                pivot.transform.localPosition = Vector3.up * 1.68f;
                box.transform.position = new Vector3(0, .5f, 44.5f);
                box.AddComponent<Rigidbody>().useGravity = false;
                box.AddComponent<BoxCollider>(); box.AddComponent<ManipulableBody>();
                sentinel.AddComponent<SentinelController>();
                var events = new List<string>();
                Type type = Type.GetType("Fracture.QA.EquivalenceWorld, Assembly-CSharp", true);
                object world = Activator.CreateInstance(type, new object[] {
                    (Action<string, string, string, string, Vector3, string>)((name, actor, target, value, p, detail) => events.Add(name)) });
                type.GetField("Input").SetValue(world, _reader);
                type.GetField("_pivot", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(world, pivot.transform);
                var targets = (Dictionary<string, Transform>)type.GetField("_targets", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(world);
                targets.Add("S1", sentinel.transform); targets.Add("C3", box.transform);
                var sequence = new EquivalenceInputSequence("T4"); sequence.ResumeAt(16);
                MethodInfo prepare = type.GetMethod("Prepare");
                foreach (ulong tick in new[] { 0UL, 1UL, 21UL })
                    prepare.Invoke(world, new object[] { sequence, new SimulationStep(tick, 1f / 64, tick / 64d), true, null, false });
                Assert.That(sequence.Yaw, Is.EqualTo(-90).Within(.01));
                Assert.That(sequence.Pitch, Is.GreaterThan(0));
                Assert.That(sequence.Sample(new SimulationStep(21, 1f / 64, 21 / 64d)).AbilityPressed, Is.True);
                Assert.That(_root.transform.position, Is.EqualTo(new Vector3(-2, 0, 3)));
                Assert.That(box.transform.position, Is.EqualTo(new Vector3(0, .5f, 44.5f)));
                Assert.That(events, Does.Not.Contain("stage"));
                Assert.That(events, Does.Not.Contain("qa_clock"));
                Assert.That(events, Does.Not.Contain("qa_body_place"));
            }
            finally { Object.DestroyImmediate(box); Object.DestroyImmediate(sentinel); Object.DestroyImmediate(pivot); }
        }

        [SetUp]
        public void Setup()
        {
            SimulationInstrumentation.BootInput = null;
            SimulationInstrumentation.Observer = null;
            _cursor = Cursor.lockState; _visible = Cursor.visible;
            _root = new GameObject("Lector de equivalencia");
            _root.SetActive(false);
            _reader = _root.AddComponent<PlayerInputReader>();
            _data = ScriptableObject.CreateInstance<PlayerMovementData>();
            Set("_movementData", _data);
            _asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap map = _asset.AddActionMap("Player");
            foreach (string name in new[] { "Move", "Look", "Jump", "Sprint", "Attack", "Interact", "Retry", "Previous", "Next" })
            {
                bool vector = name == "Move" || name == "Look";
                InputAction action = map.AddAction(name, vector ? InputActionType.Value : InputActionType.Button,
                    expectedControlLayout: vector ? "Vector2" : "Button");
                var reference = InputActionReference.Create(action);
                _references.Add(reference);
                Set("_" + char.ToLowerInvariant(name[0]) + name.Substring(1), reference);
            }
            _root.SetActive(true);
            Set("_focused", false);
            Cursor.lockState = CursorLockMode.None;
        }

        [TearDown]
        public void Teardown()
        {
            SimulationInstrumentation.BootInput = null;
            SimulationInstrumentation.Observer = null;
            Object.DestroyImmediate(_root);
            foreach (var reference in _references) Object.DestroyImmediate(reference);
            _references.Clear();
            Object.DestroyImmediate(_asset); Object.DestroyImmediate(_data);
            Cursor.lockState = _cursor; Cursor.visible = _visible;
        }

        private void Set(string name, object value) => typeof(PlayerInputReader)
            .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_reader, value);

        [Test]
        public void ScriptedMagnetismUsesSelectionEventsAndLifeBlockDiscardsAllMagneticActions()
        {
            _reader.SetMagnetismAvailable(true);
            int selections = 0, signs = 0;
            _reader.SelectedAbilityChanged += _ => ++selections;
            _reader.MagneticPolarityChanged += _ => ++signs;
            var frame = new PlayerInputFrame(Vector2.zero, 10, 20, false, false, 0, true, 1,
                AbilityKind.Magnetism, magneticPolarity: MagneticPolarity.Negative,
                magnetismRemovePressed: true, magnetismResetPressed: true);
            _reader.ScriptedInput = new Source { Frame = frame };
            _reader.SetGameplayEnabled(true);
            Assert.That(_reader.ConsumeFrame(new SimulationStep(1, .02f, 0)), Is.EqualTo(frame));
            _reader.ConsumeFrame(new SimulationStep(2, .02f, .02));
            Assert.That(_reader.SelectedAbility, Is.EqualTo(AbilityKind.Magnetism));
            Assert.That(_reader.SelectedPolarity, Is.EqualTo(MagneticPolarity.Negative));
            Assert.That(selections, Is.EqualTo(1)); Assert.That(signs, Is.EqualTo(1));
            _reader.SetGameplayEnabled(false);
            var blocked = _reader.ConsumeFrame(new SimulationStep(3, .02f, .04));
            Assert.That(blocked.AbilityPressed || blocked.MagnetismRemovePressed || blocked.MagnetismResetPressed, Is.False);
        }

        [Test]
        public void BootstrapWithoutQAArgumentsCreatesNoRunnerAndLeavesPortsNull()
        {
            if (Array.Exists(Environment.GetCommandLineArgs(), a => a.StartsWith("-fracture-qa-", StringComparison.Ordinal)))
                Assert.Ignore("Ejecutar EditMode sin argumentos QA de Play.");
            Type runner = Type.GetType("Fracture.QA.EquivalenceRunner, Assembly-CSharp", true);
            int before = Object.FindObjectsByType(runner, FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            runner.GetMethod("Boot", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
            Assert.That(Object.FindObjectsByType(runner, FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Is.EqualTo(before));
            Assert.That(SimulationInstrumentation.BootInput, Is.Null);
            Assert.That(SimulationInstrumentation.Observer, Is.Null);
        }

        [Test]
        public void DefaultIsInertAndStepOverloadPreservesLegacyFrameWithoutAllocation()
        {
            Assert.That(_reader.ScriptedInput, Is.Null);
            var step = new SimulationStep(1, .02f, .02);
            PlayerInputFrame legacy = _reader.ConsumeFrame();
            Assert.That(_reader.ConsumeFrame(step), Is.EqualTo(legacy));
            // Calentar JIT fuera de la medición. La ruta inactiva no crea guiones, delegates ni frames de heap.
            for (int i = 0; i < 100; ++i) _reader.ConsumeFrame(step);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; ++i) _reader.ConsumeFrame(step);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.That(bytes, Is.Zero);
            Assert.That(_reader.IsCapturing, Is.False);
            Assert.That(_asset.enabled, Is.False);
        }

        [Test]
        public void ActiveOverridesEveryControlWithoutFocusOrCursorAndPublishesSelectionOnce()
        {
            var frame = new PlayerInputFrame(new Vector2(.4f, .6f), 128, -23, true, true, 7,
                true, 11, AbilityKind.Gravity, true, true);
            var source = new Source { Frame = frame };
            int selections = 0;
            _reader.SelectedAbilityChanged += _ => ++selections;
            _reader.ScriptedInput = source;
            Assert.That(_reader.ConsumeFrame(new SimulationStep(1, .02f, 0)), Is.EqualTo(frame));
            Assert.That(_reader.Orientation, Is.EqualTo(new Vector2(128, -23)));
            Assert.That(_reader.SelectedAbility, Is.EqualTo(AbilityKind.Gravity));
            Assert.That(_reader.RetryHeld, Is.True);
            Assert.That(_reader.IsCapturing, Is.True);
            Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            _reader.ConsumeFrame(new SimulationStep(2, .02f, .02));
            Assert.That(selections, Is.EqualTo(1));
            Assert.That(source.Calls, Is.EqualTo(2));
        }

        [Test]
        public void ActiveStillRespectsLifeAndVictoryBlockButRetrySurvives()
        {
            _reader.ScriptedInput = new Source { Frame = new PlayerInputFrame(Vector2.one, 30, 20, true,
                true, 1, true, 1, AbilityKind.Gravity, true, true) };
            _reader.SetGameplayEnabled(false, releaseCursor: true);
            PlayerInputFrame f = _reader.ConsumeFrame(new SimulationStep(1, .02f, 0));
            Assert.That(f.Move, Is.EqualTo(Vector2.zero));
            Assert.That(f.JumpPressed || f.AbilityPressed || f.SprintHeld || f.InteractHeld, Is.False);
            Assert.That(f.RetryHeld, Is.True);
            Assert.That(_reader.IsCapturing, Is.False);
        }

        [Test]
        public void RemovingOverrideStopsSamplingAndDiscardsHardwareEdges()
        {
            var source = new Source { Frame = new PlayerInputFrame(Vector2.up, 10, 20, true, true, 1) };
            Set("_producedJumps", 3UL); Set("_producedAbilities", 4UL);
            _reader.ScriptedInput = source;
            _reader.ConsumeFrame(new SimulationStep(1, .02f, 0));
            _reader.ScriptedInput = null;
            PlayerInputFrame f = _reader.ConsumeFrame(new SimulationStep(2, .02f, .02));
            Assert.That(source.Calls, Is.EqualTo(1));
            Assert.That(f.Move, Is.EqualTo(Vector2.zero));
            Assert.That(f.JumpPressed || f.AbilityPressed || f.RetryHeld, Is.False);
            Assert.That(f.JumpSequence, Is.EqualTo(3));
        }

        [Test]
        public void DeviceCallbacksAndUpdateCannotMixWithScript()
        {
            _reader.ScriptedInput = new Source();
            Set("_focused", true);
            foreach (string method in new[] { "OnJump", "OnAttack", "OnNext", "OnPrevious" })
                typeof(PlayerInputReader).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance)
                    .Invoke(_reader, new object[] { default(InputAction.CallbackContext) });
            Assert.That(typeof(PlayerInputReader).GetField("_producedJumps", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(_reader), Is.EqualTo(0UL));
            Assert.That(typeof(PlayerInputReader).GetField("_producedAbilities", BindingFlags.NonPublic | BindingFlags.Instance)
                .GetValue(_reader), Is.EqualTo(0UL));
            Assert.That(_reader.SelectedAbility, Is.EqualTo(AbilityKind.Push));
            _reader.ResetOrientation(30, 20);
            typeof(PlayerInputReader).GetMethod("Update", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(_reader, null);
            Assert.That(_reader.Orientation, Is.EqualTo(new Vector2(30, 20)));
        }

        [Test]
        public void RepeatedFusionPollDoesNotQueueASecondShotAndLifeChangeInvalidatesCache()
        {
            Type type = Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
            object mapper = Activator.CreateInstance(type);
            MethodInfo map = type.GetMethod("MapScripted");
            var edge = new PlayerInputFrame(Vector2.zero, 0, 0, false, true, 1, true, 1);
            object first = map.Invoke(mapper, new object[] { edge, true, 10UL, 1 });
            object repeated = map.Invoke(mapper, new object[] { edge, true, 10UL, 1 });
            Assert.That(repeated, Is.EqualTo(first));
            foreach (ulong tick in new[] { 11UL, 12UL })
            {
                object next = map.Invoke(mapper, new object[] { default(PlayerInputFrame), true, tick, 1 });
                object buttons = next.GetType().GetField("Buttons").GetValue(next);
                MethodInfo isSet = buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod);
                foreach (int bit in new[] { 0, 2 }) Assert.That(isSet.Invoke(buttons, new object[] { bit }), Is.False);
            }
            object newLife = map.Invoke(mapper, new object[] { default(PlayerInputFrame), true, 12UL, 2 });
            Assert.That(newLife.GetType().GetField("LifeGeneration").GetValue(newLife), Is.EqualTo(2));
        }

        [Test]
        public void HeldScriptedFireCrossesFrozenClientGapAsOneNormalFusionEdge()
        {
            Type type = Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
            object mapper = Activator.CreateInstance(type);
            MethodInfo map = type.GetMethod("MapScriptedHeld");
            int received = 0, first = -1; bool previous = false;
            object previousButtons = null;
            for (ulong tick = 3031; tick <= 3052; ++tick)
            {
                var frame = new PlayerInputFrame(Vector2.zero, -33.57857f, 58.59567f, false, false, 0,
                    tick == 3032, tick >= 3032 ? 2UL : 1UL);
                bool held = tick >= 3032 && tick < 3048;
                object input = map.Invoke(mapper, new object[] { frame, true, tick, 1, held });
                Assert.That(map.Invoke(mapper, new object[] { frame, true, tick, 1, held }), Is.EqualTo(input));
                object buttons = input.GetType().GetField("Buttons").GetValue(input);
                MethodInfo isSet = buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod);
                bool fire = (bool)isSet.Invoke(buttons, new object[] { 2 });
                ulong hostTick = tick + 1;
                if (hostTick >= 3033 && hostTick <= 3043) continue;
                if (previousButtons == null) previousButtons = Activator.CreateInstance(buttons.GetType());
                var wasPressed = buttons.GetType().GetMethods().Single(m => m.Name == "WasPressed" && !m.IsGenericMethod);
                if ((bool)wasPressed.Invoke(buttons, new object[] { previousButtons, 2 }))
                { ++received; first = (int)hostTick; }
                previousButtons = buttons;
                previous = fire;
            }
            Assert.That(received, Is.EqualTo(1));
            Assert.That(first, Is.EqualTo(3044));
            Assert.That(previous, Is.False);
            object blocked = map.Invoke(mapper, new object[] { default(PlayerInputFrame), false, 3053UL, 2, true });
            object blockedButtons = blocked.GetType().GetField("Buttons").GetValue(blocked);
            var query = blockedButtons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod);
            Assert.That(query.Invoke(blockedButtons, new object[] { 2 }), Is.False);
        }
    }
}
