using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    // D-069c: pasos, salto, aterrizaje, recogidas y disparo base. Reglas puras; nunca reproduce audio.
    public sealed class SoundCuesD069cTests
    {
        private const float Dt = 1f / 60f;

        private static FootstepEvent[] Walk(ref FootstepCadence cadence, ref Vector3 position, Vector3 velocity, int frames)
        {
            var events = new FootstepEvent[frames];
            for (int i = 0; i < frames; ++i) { position += velocity * Dt; events[i] = cadence.Step(position, Dt); }
            return events;
        }

        private static int Count(FootstepEvent[] events, FootstepEvent kind)
        {
            int n = 0; foreach (var e in events) if (e == kind) ++n; return n;
        }

        [Test]
        public void WalkingAndRunningGiveStepsAtTheirCadence()
        {
            var cadence = new FootstepCadence(); var p = Vector3.zero; cadence.Step(p, Dt);
            var walk = Walk(ref cadence, ref p, new Vector3(4.5f, 0, 0), 120);
            Assert.That(Count(walk, FootstepEvent.Walk), Is.InRange(3, 5), "2 s andando a 4,5 m/s");
            Assert.That(Count(walk, FootstepEvent.Run), Is.Zero);
            var run = Walk(ref cadence, ref p, new Vector3(0, 0, 7f), 120);
            Assert.That(Count(run, FootstepEvent.Run), Is.InRange(4, 6), "2 s corriendo a 7 m/s");
            var still = Walk(ref cadence, ref p, Vector3.zero, 120);
            Assert.That(Count(still, FootstepEvent.Walk) + Count(still, FootstepEvent.Run), Is.Zero, "quieto: sin pasos");
        }

        [Test]
        public void JumpAndLandSoundOnceAndStepsPauseInTheAir()
        {
            var cadence = new FootstepCadence(); var p = Vector3.zero; cadence.Step(p, Dt);
            Walk(ref cadence, ref p, new Vector3(4.5f, 0, 0), 30);
            // Salto balístico de 1,2 m (v0 ≈ 4,85 m/s) hasta volver al suelo.
            float vy = 4.85f; int jumps = 0, lands = 0, steps = 0;
            for (int i = 0; i < 200; ++i)
            {
                vy -= 9.81f * Dt; p += new Vector3(4.5f * Dt, vy * Dt, 0);
                if (p.y <= 0f) { p.y = 0f; vy = 0f; }
                var e = cadence.Step(p, Dt);
                if (e == FootstepEvent.Jump) ++jumps; else if (e == FootstepEvent.Land) ++lands;
                else if (e == FootstepEvent.Walk && i < 55) ++steps;
            }
            Assert.That(jumps, Is.EqualTo(1)); Assert.That(lands, Is.EqualTo(1));
            Assert.That(steps, Is.Zero, "en el aire no hay pasos");
        }

        [Test]
        public void StairStepSpikeAndTeleportAreNotJumpsOrSteps()
        {
            var cadence = new FootstepCadence(); var p = Vector3.zero; cadence.Step(p, Dt);
            p += new Vector3(.07f, .3f, 0);
            Assert.That(cadence.Step(p, Dt), Is.EqualTo(FootstepEvent.None), "un escalón no es un salto");
            p += new Vector3(.07f, 0, 0);
            Assert.That(cadence.Step(p, Dt), Is.Not.EqualTo(FootstepEvent.Jump));
            p += new Vector3(40f, 0, 0);
            Assert.That(cadence.Step(p, Dt), Is.EqualTo(FootstepEvent.None), "reaparición/teletransporte");
            Assert.That(cadence.Step(p, 0f), Is.EqualTo(FootstepEvent.None), "pausa");
        }

        private static readonly EnergySettings Energy = new EnergySettings(100, 50, 10, 10, 10, 10, 25, 15, 2, 8, 100, 1);
        private static PlayerResourceSnapshot Res(ulong player, float energy, ulong generation = 1, float health = 100)
            => new PlayerResourceSnapshot(new PlayerId(player), generation, 1, health, energy);

        [Test]
        public void EnergyPickupIsAJumpNotRegeneration()
        {
            Assert.That(EnergyHudView.IsPickup(Res(1, 40), Res(1, 65), Energy), Is.True, "cápsula");
            Assert.That(EnergyHudView.IsPickup(Res(1, 40), Res(1, 40.2f), Energy), Is.False, "regeneración");
            Assert.That(EnergyHudView.IsPickup(default, Res(1, 65), Energy), Is.False, "primera foto");
            Assert.That(EnergyHudView.IsPickup(Res(1, 40), Res(2, 65), Energy), Is.False, "otro jugador");
            Assert.That(EnergyHudView.IsPickup(Res(1, 10), Res(1, 50, generation: 2), Energy), Is.False, "reaparición");
            Assert.That(EnergyHudView.IsPickup(Res(1, 10, health: 0), Res(1, 50), Energy), Is.False, "derribado");
        }

        private static WeaponInventorySnapshot Inv(params WeaponPartSnapshot[] parts)
            => new WeaponInventorySnapshot(1, InstalledWeapons.None, parts);

        [Test]
        public void WeaponPartPickupSoundsOnlyOnANewCollection()
        {
            var a = new WeaponPartSnapshot(1, 1, WeaponPartState.Collected);
            var aReserved = new WeaponPartSnapshot(1, 1, WeaponPartState.ReservedForGrenade);
            var b = new WeaponPartSnapshot(2, 1, WeaponPartState.Collected);
            Assert.That(InventoryView.CollectedPart(null, Inv(a)), Is.False, "primera foto: base");
            Assert.That(InventoryView.CollectedPart(Inv(), Inv(a)), Is.True);
            Assert.That(InventoryView.CollectedPart(Inv(new WeaponPartSnapshot(1, 1, WeaponPartState.Available)), Inv(a)), Is.True);
            Assert.That(InventoryView.CollectedPart(Inv(a), Inv(a)), Is.False, "sin cambios");
            Assert.That(InventoryView.CollectedPart(Inv(aReserved), Inv(a)), Is.False, "vuelve de la granada");
            Assert.That(InventoryView.CollectedPart(Inv(a), Inv(a, b)), Is.True);
        }

        [TestCase(SoundCue.Shot), TestCase(SoundCue.Footstep), TestCase(SoundCue.Jump), TestCase(SoundCue.Land),
         TestCase(SoundCue.Pickup), TestCase(SoundCue.Push)]
        public void EveryD069cCueHasAGeneratedClip(SoundCue cue)
        {
            var clip = Resources.Load<AudioClip>("Audio/SFX/SFX_" + cue);
            Assert.That(clip, Is.Not.Null, "falta el clip generado de " + cue);
            Assert.That(clip.length, Is.InRange(0.08f, 2.5f));
        }

        [Test]
        public void D069cCuesAreAppendedWithoutMovingExistingOnes()
        {
            Assert.That((int)SoundCue.Damage, Is.EqualTo(15));
            Assert.That((int)SoundCue.Shot, Is.EqualTo(16));
            Assert.That((int)SoundCue.Pickup, Is.EqualTo(20));
        }
    }
}
