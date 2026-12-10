using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    // D-069b: reglas puras de los sonidos nuevos (daño, fin del vuelo de la granada) y un clip generado por señal.
    // Nunca crea emisores ni reproduce audio.
    public sealed class SoundCuesD069bTests
    {
        private static PlayerHealthHudSnapshot Hud(ulong player, float health, bool downed = false,
            CampaignRecoveryPhase phase = CampaignRecoveryPhase.Playing)
            => new PlayerHealthHudSnapshot(new PlayerHealthSnapshot(new PlayerId(player), health, 100f, 1, PlayerDamageCause.None, 0d),
                downed, default, false, 3, phase, default, LevelId.N1, 0d, false);

        [Test]
        public void DamageSoundsOnlyWhenTheSamePlayerLosesHealthWhilePlaying()
        {
            Assert.That(PlayerHealthView.IsDamage(Hud(1, 100), Hud(1, 92)), Is.True);
            Assert.That(PlayerHealthView.IsDamage(default, Hud(1, 50)), Is.False, "primer snapshot: silencio");
            Assert.That(PlayerHealthView.IsDamage(Hud(1, 100), Hud(2, 50)), Is.False, "otro jugador");
            Assert.That(PlayerHealthView.IsDamage(Hud(1, 50), Hud(1, 80)), Is.False, "curación");
            Assert.That(PlayerHealthView.IsDamage(Hud(1, 10), Hud(1, 0, downed: true)), Is.False, "el derribo tiene su sonido");
            Assert.That(PlayerHealthView.IsDamage(Hud(1, 100), Hud(1, 60, phase: CampaignRecoveryPhase.GameOver)), Is.False);
            Assert.That(PlayerHealthView.IsDamage(Hud(1, 100, phase: CampaignRecoveryPhase.Restoring), Hud(1, 60)), Is.False,
                "restaurar con menos salud no es daño");
        }

        [Test]
        public void ClearingTheGrenadePresentationDoesNotDetonate()
        {
            var go = new GameObject("granada");
            int ended = 0; System.Action<Vector3> count = _ => ended++;
            GrenadeSceneConfig.FlightEnded += count;
            try
            {
                var config = go.AddComponent<GrenadeSceneConfig>();
                var visual = new GameObject("visual"); visual.transform.SetParent(go.transform);
                typeof(GrenadeSceneConfig).GetField("_visual", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(config, visual);
                var flight = new GrenadeFlight(3, new PlayerId(1), AbilityKind.Push, default, Vector3.one, Vector3.zero, Vector3.forward, 1d);
                config.PresentFlight(flight); config.ClearFlight();
                Assert.That(ended, Is.Zero, "reinicio o cierre con granada en vuelo: sin detonación");
                config.PresentFlight(flight); config.PresentFlight(default);
                Assert.That(ended, Is.EqualTo(1), "fin real del vuelo: una detonación");
            }
            finally { GrenadeSceneConfig.FlightEnded -= count; Object.DestroyImmediate(go); }
        }

        [Test]
        public void GrenadeDetonationSoundsWhenAShownFlightEnds()
        {
            var flight = new GrenadeFlight(7, new PlayerId(1), AbilityKind.Push, default, Vector3.zero, Vector3.zero, Vector3.forward, 1d);
            Assert.That(GrenadeSceneConfig.EndsFlight(0, flight), Is.False, "sin vuelo previo");
            Assert.That(GrenadeSceneConfig.EndsFlight(7, flight), Is.False, "mismo vuelo en curso");
            Assert.That(GrenadeSceneConfig.EndsFlight(7, default), Is.True, "el vuelo termina");
            Assert.That(GrenadeSceneConfig.EndsFlight(6, flight), Is.True, "un vuelo nuevo sustituye al anterior");
        }

        [TestCase(SoundCue.Magnetism), TestCase(SoundCue.Wind), TestCase(SoundCue.Grenade), TestCase(SoundCue.Beam), TestCase(SoundCue.Damage)]
        public void EveryNewCueHasAnAudibleGeneratedClip(SoundCue cue)
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX/SFX_" + cue);
            Assert.That(clip, Is.Not.Null, "falta el clip generado de " + cue);
            Assert.That(clip.length, Is.InRange(0.2f, 3.5f));
        }

        [Test]
        public void NewCuesAreAppendedWithoutMovingExistingOnes()
        {
            Assert.That((int)SoundCue.DeviceAbilityInstalled, Is.EqualTo(10));
            Assert.That((int)SoundCue.Magnetism, Is.EqualTo(11));
            Assert.That((int)SoundCue.Damage, Is.EqualTo(15));
        }
    }
}
