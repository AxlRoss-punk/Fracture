using System;
using System.Reflection;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Fracture.Tests.EditMode
{
    public sealed class NetParityInputTests
    {
        private static Type Mapper => Type.GetType("Fracture.Networking.FusionAdapter.NetInputMapper, Fracture.Networking.Fusion", true);
        private static object Map(object mapper, PlayerInputFrame frame, bool capturing = true)
            => Mapper.GetMethod("Map").Invoke(mapper, new object[] { frame, capturing });
        private static T Field<T>(object value, string field) => (T)value.GetType().GetField(field).GetValue(value);
        private static bool Button(object value, int button)
        {
            object buttons = Field<object>(value, "Buttons");
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { button });
        }

        [TestCase(AbilityKind.Push), TestCase(AbilityKind.Gravity)]
        public void NetworkInputUsesTheConsumedOfflineFrame(AbilityKind kind)
        {
            object mapper = Activator.CreateInstance(Mapper);
            var frame = new PlayerInputFrame(new Vector2(0.4f, 0.6f), 128f, -23f, true, true, 1,
                true, 1, kind, true, true);
            object input = Map(mapper, frame);
            Assert.That(Field<Vector2>(input, "Move"), Is.EqualTo(frame.Move));
            Assert.That(Field<float>(input, "Yaw"), Is.EqualTo(frame.Yaw));
            Assert.That(Field<float>(input, "Pitch"), Is.EqualTo(frame.Pitch));
            foreach (int bit in new[] { 0, 1, 2, 4, 5 }) Assert.That(Button(input, bit), Is.True, "Botón " + bit);
            Assert.That(Button(input, 3), Is.EqualTo(kind == AbilityKind.Gravity));
        }

        [TestCase(0, 3), TestCase(3, 5), TestCase(5, 7)]
        public void CheckpointRespawnAndCommonRestartRejectThePreviousLifeInputEvenWithHeldActions(int oldLife, int newLife)
        {
            object mapper = Activator.CreateInstance(Mapper);
            object oldInput = Map(mapper, new PlayerInputFrame(Vector2.one, 120, 25, true, true, 1,
                true, 1, AbilityKind.Gravity, true, true));
            FieldInfo generation = oldInput.GetType().GetField("LifeGeneration");
            generation.SetValue(oldInput, oldLife);
            MethodInfo matches = oldInput.GetType().GetMethod("MatchesLife");
            Assert.That(matches.Invoke(oldInput, new object[] { oldLife }), Is.True);
            Assert.That(Button(oldInput, 5), Is.True, "La pulsación antigua puede seguir viajando por la red.");
            Assert.That(matches.Invoke(oldInput, new object[] { newLife }), Is.False,
                "No debe sobrescribir la orientación restaurada ni reactivar habilidades/R.");
            object currentInput = Map(mapper, default);
            generation.SetValue(currentInput, newLife);
            Assert.That(matches.Invoke(currentInput, new object[] { newLife }), Is.True);
            Assert.That(matches.Invoke(currentInput, new object[] { oldLife }), Is.False, "Tampoco se acepta una época futura.");
        }

        [TestCase(0), TestCase(2)]
        public void QuickActionsRemainSeparateEdgesAndCaptureLossDropsQueuedActions(int bit)
        {
            object mapper = Activator.CreateInstance(Mapper);
            var edge = new PlayerInputFrame(Vector2.zero, 0, 0, false, true, 1, true, 1);
            Assert.That(Button(Map(mapper, edge), bit), Is.True);
            Assert.That(Button(Map(mapper, edge), bit), Is.False, "Liberación entre dos pulsaciones consumidas.");
            // Liberación con la misma selección (Push): F5-02 b2 descarta disparos en cola al cambiar de habilidad.
            var release = new PlayerInputFrame(Vector2.zero, 0, 0, false, false, 1, false, 1);
            Assert.That(Button(Map(mapper, release), bit), Is.True, "Segundo flanco conservado.");
            Map(mapper, edge); // queda pendiente mientras se libera el botón
            Map(mapper, release, false); // Escape, pérdida de foco, derribo o victoria
            Assert.That(Button(Map(mapper, release), bit), Is.False, "No reaparece un uso antiguo al recuperar captura.");
        }

        [Test]
        public void GameplayBlockDiscardsPendingAttackAndJumpAndReleasesCursor()
        {
            var root = new GameObject("Lector sin captura");
            root.SetActive(false);
            var reader = root.AddComponent<PlayerInputReader>();
            try
            {
                Set(reader, "_producedJumps", 2UL);
                Set(reader, "_producedAbilities", 3UL);
                reader.SetGameplayEnabled(false, releaseCursor: true);
                var frame = reader.ConsumeFrame();
                Assert.That(frame.Move, Is.EqualTo(Vector2.zero));
                Assert.That(frame.JumpPressed || frame.AbilityPressed || frame.InteractHeld, Is.False);
                Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
                Assert.That(Cursor.visible, Is.True);
                Assert.That(Get<ulong>(reader, "_consumedJumps"), Is.EqualTo(2UL));
                Assert.That(Get<ulong>(reader, "_consumedAbilities"), Is.EqualTo(3UL));
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void NetworkRetryRemainsAvailableWithCursorReleasedAfterVictory()
        {
            var frame = new PlayerInputFrame(Vector2.one, 10, 20, true, true, 1, true, 1,
                AbilityKind.Push, true, true);
            object input = Map(Activator.CreateInstance(Mapper), frame, false);
            Assert.That(Button(input, 5), Is.True);
            foreach (int bit in new[] { 0, 1, 2, 4 }) Assert.That(Button(input, bit), Is.False);
            Assert.That(Field<Vector2>(input, "Move"), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void LostFocusReleasesCursorAndDiscardsLookAndPendingEdges()
        {
            var root = new GameObject("Foco");
            root.SetActive(false);
            var reader = root.AddComponent<PlayerInputReader>();
            try
            {
                Set(reader, "_producedJumps", 4UL);
                Set(reader, "_producedAbilities", 5UL);
                typeof(PlayerInputReader).GetMethod("OnApplicationFocus", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(reader, new object[] { false });
                Assert.That(Get<bool>(reader, "_focused"), Is.False);
                Assert.That(Get<bool>(reader, "_discardLook"), Is.True);
                Assert.That(Get<ulong>(reader, "_consumedJumps"), Is.EqualTo(4UL));
                Assert.That(Get<ulong>(reader, "_consumedAbilities"), Is.EqualTo(5UL));
                Assert.That(Cursor.lockState, Is.EqualTo(CursorLockMode.None));
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static T Get<T>(object target, string field)
            => (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }
}
