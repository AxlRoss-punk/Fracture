using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>D-064: resistencia de carrera compartida por Offline (PlayerMovementModel) y Fusion (NetPlayer).</summary>
    public sealed class D064StaminaTests
    {
        private const float Dt = .02f;
        private PlayerMovementData _data;

        [SetUp] public void SetUp() => _data = AssetDatabase.LoadAssetAtPath<PlayerMovementData>("Assets/_SO/Gameplay/PlayerMovementData_Default.asset");

        private static int Ticks(float seconds) => Mathf.RoundToInt(seconds / Dt);

        [Test]
        public void ElAssetCompartidoLimitaLaCarrera()
        {
            Assert.That(_data.IsValid && _data.UsesStamina, Is.True);
            Assert.That(_data.StaminaMax, Is.EqualTo(100f));
            Assert.That(_data.IdleRegen, Is.GreaterThan(_data.WalkRegen), "quieto recarga más rápido que caminando");
            Assert.That(_data.WalkRegen, Is.GreaterThan(0f), "caminando también recarga, despacio");
        }

        [Test]
        public void CorrerGastaHastaAgotarYLuegoCamina()
        {
            var s = PlayerStaminaState.Full(_data);
            float secondsToEmpty = _data.StaminaMax / _data.SprintDrain;
            int ran = 0;
            for (int i = 0; i < Ticks(secondsToEmpty + 1f); i++)
                if (PlayerStaminaRules.Step(_data, ref s, true, Vector2.up, true, Dt)) ran++;
            Assert.That(ran * Dt, Is.EqualTo(secondsToEmpty).Within(Dt * 1.5f));
            Assert.That(s.Exhausted, Is.True);
            Assert.That(PlayerStaminaRules.Step(_data, ref s, true, Vector2.up, true, Dt), Is.False, "agotado no corre aunque mantenga Shift");
        }

        [Test]
        public void AgotadoNoVuelveACorrerHastaElUmbral()
        {
            var s = new PlayerStaminaState { Value = 0f, Exhausted = true };
            int guard = 0;
            while (s.Exhausted && guard++ < 10000)
            {
                Assert.That(s.Value, Is.LessThan(_data.StaminaResumeAt), "agotado solo hasta el umbral");
                // Mantener Shift moviéndose mientras está agotado no corre y recarga como caminar.
                Assert.That(PlayerStaminaRules.Step(_data, ref s, true, Vector2.up, true, Dt), Is.False);
            }
            Assert.That(s.Exhausted, Is.False);
            Assert.That(s.Value, Is.GreaterThanOrEqualTo(_data.StaminaResumeAt));
            Assert.That(guard * Dt, Is.EqualTo(_data.StaminaResumeAt / _data.WalkRegen).Within(Dt * 2f));
            Assert.That(PlayerStaminaRules.Step(_data, ref s, true, Vector2.up, true, Dt), Is.True);
        }

        [Test]
        public void QuietoRecargaMasRapidoQueCaminando()
        {
            var walk = new PlayerStaminaState { Value = 10f };
            var idle = new PlayerStaminaState { Value = 10f };
            for (int i = 0; i < Ticks(1f); i++)
            {
                PlayerStaminaRules.Step(_data, ref walk, false, Vector2.up, true, Dt);
                PlayerStaminaRules.Step(_data, ref idle, true, Vector2.zero, true, Dt); // Shift sin moverse no gasta
            }
            Assert.That(walk.Value, Is.EqualTo(10f + _data.WalkRegen).Within(.01f));
            Assert.That(idle.Value, Is.EqualTo(10f + _data.IdleRegen).Within(.01f));
            Assert.That(idle.Value, Is.GreaterThan(walk.Value));
        }

        [Test]
        public void ElModeloOfflineCaminaAlAgotarseYReaparecerRellena()
        {
            var model = new PlayerMovementModel(_data);
            var frame = new PlayerInputFrame(Vector2.up, 0f, 0f, true, false, 0);
            var step = new SimulationStep(0, Dt, 0d);
            for (int i = 0; i < Ticks(_data.StaminaMax / _data.SprintDrain + 1f); i++) model.Simulate(frame, step, true);
            Assert.That(model.Stamina.Exhausted, Is.True);
            Assert.That(model.SprintingEffective, Is.False);
            Assert.That(model.HorizontalVelocity.magnitude, Is.EqualTo(_data.WalkSpeed).Within(.001f));
            model.ResetMotion();
            Assert.That(model.Stamina.Value, Is.EqualTo(_data.StaminaMax));
            Assert.That(model.Stamina.Exhausted, Is.False);
        }

        [Test]
        public void TrasCorrerEsperaElRetardoYEnElAireNoRecarga()
        {
            var s = PlayerStaminaState.Full(_data);
            PlayerStaminaRules.Step(_data, ref s, true, Vector2.up, true, Dt);
            float afterRun = s.Value;
            Assert.That(s.RegenWait, Is.EqualTo(_data.StaminaRegenDelay));
            for (int i = 0; i < Ticks(_data.StaminaRegenDelay); i++) PlayerStaminaRules.Step(_data, ref s, false, Vector2.zero, true, Dt);
            Assert.That(s.Value, Is.EqualTo(afterRun), "no recarga durante el retardo");
            for (int i = 0; i < 10; i++) PlayerStaminaRules.Step(_data, ref s, false, Vector2.zero, false, Dt);
            Assert.That(s.Value, Is.EqualTo(afterRun), "no recarga en el aire");
            Assert.That(PlayerStaminaRules.Step(_data, ref s, true, Vector2.up, false, Dt), Is.True, "en el aire corre y gasta");
            Assert.That(s.Value, Is.LessThan(afterRun));
            for (int i = 0; i < Ticks(_data.StaminaRegenDelay) + 5; i++) PlayerStaminaRules.Step(_data, ref s, false, Vector2.zero, true, Dt);
            Assert.That(s.Value, Is.GreaterThan(afterRun - _data.SprintDrain * Dt), "en el suelo y pasado el retardo, recarga");
        }

        [Test]
        public void SinResistenciaConfiguradaLaCarreraEsLibre()
        {
            var free = ScriptableObject.CreateInstance<PlayerMovementData>();
            try
            {
                Assert.That(free.UsesStamina, Is.False);
                var s = PlayerStaminaState.Full(free);
                for (int i = 0; i < 1000; i++) Assert.That(PlayerStaminaRules.Step(free, ref s, true, Vector2.up, true, Dt), Is.True);
            }
            finally { Object.DestroyImmediate(free); }
        }

        [Test]
        public void DatosInvalidosNoPasanLaValidacion()
        {
            var bad = Object.Instantiate(_data);
            try
            {
                var so = new SerializedObject(bad);
                so.FindProperty("_staminaResumeAt").floatValue = 150f; so.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(bad.IsValid, Is.False, "el umbral de reanudación no puede superar el máximo");
                so.FindProperty("_staminaResumeAt").floatValue = 35f; so.FindProperty("_idleRegen").floatValue = 1f; so.ApplyModifiedPropertiesWithoutUndo();
                Assert.That(bad.IsValid, Is.False, "quieto no puede recargar más lento que caminando");
            }
            finally { Object.DestroyImmediate(bad); }
        }
    }
}
