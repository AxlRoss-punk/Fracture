using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class CamouflagePlayerSamplerTests
    {
        private static readonly CamouflageSettings Settings = new CamouflageSettings(1f, 2f, .5f, 2f, 1f);
        private const float Dt = .02f;
        private static CamouflagePlayerSampler Player()
        { var player = new CamouflagePlayerSampler(); player.Observe(1, 1, true); return player; }
        private static void Wait(CamouflagePlayerSampler player, int ticks = 50, Vector3 feet = default)
        { for (int i = 0; i < ticks; ++i) player.Step(Settings, feet, true, false, false, false, Dt); }

        [TestCase(false), TestCase(true)]
        public void TwoPlayersAreIndependentOfSamplingOrder(bool reverse)
        {
            var hidden = Player(); var exposed = Player();
            for (int i = 0; i < 50; ++i)
            {
                if (reverse) exposed.Step(Settings, Vector3.one * 100, true, true, true, false, Dt);
                hidden.Step(Settings, Vector3.zero, true, false, false, false, Dt);
                if (!reverse) exposed.Step(Settings, Vector3.one * 100, true, true, true, false, Dt);
            }
            Assert.That(hidden.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged));
            Assert.That(exposed.State.Status, Is.EqualTo(CamouflageStatus.Exposed));
            Assert.That(CamouflageRules.EffectFor(Settings, hidden.State.Status), Is.EqualTo(Settings.Effect));
            Assert.That(CamouflageRules.EffectFor(Settings, exposed.State.Status).IsNone, Is.True);
            Assert.That(exposed.State.Revision, Is.EqualTo(1), "La revisión ajena no se mezcla con la personal.");
        }

        [Test] public void MatchesExistingRulesForTheSameAuthoritySamples()
        {
            var player = Player(); CamouflageState expected = default;
            for (int i = 0; i < 300; ++i)
            {
                bool inside = i < 190, sprint = i >= 80 && i < 95, fired = i == 135;
                // Desplazamiento exactamente representable: velocidad real de 1 m/s.
                float dt = .125f; var feet = new Vector3(i * dt, 0, 0);
                expected = CamouflageRules.Step(Settings, expected, new CamouflageSample(inside, i == 0 ? 0 : 1, sprint, fired), dt);
                player.Step(Settings, feet, inside, sprint, true, fired, dt);
                Assert.That(player.State, Is.EqualTo(expected), "Paso " + i);
            }
        }

        [Test] public void ActualDisplacementBreaksEvenWithoutMovementIntent()
        {
            var player = Player(); Wait(player);
            player.Step(Settings, new Vector3(1, 0, 0), true, false, false, false, Dt);
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Exposed));
        }

        [Test] public void VerticalDisplacementDoesNotCountAsHorizontalSpeed()
        {
            var player = Player(); Wait(player);
            player.Step(Settings, new Vector3(0, 100, 0), true, false, false, false, Dt);
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged));
        }

        [Test] public void SprintRequiresMovementAndAffectsOnlyItsPlayer()
        {
            var one = Player(); var two = Player(); Wait(one); Wait(two);
            one.Step(Settings, Vector3.zero, true, true, false, false, Dt);
            Assert.That(one.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged), "Mayús parado no es correr.");
            one.Step(Settings, Vector3.zero, true, true, true, false, Dt);
            Assert.That(one.State.Status, Is.EqualTo(CamouflageStatus.Exposed));
            Assert.That(two.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged));
        }

        [Test] public void FireLockAndRevisionBelongOnlyToTheFiringPlayer()
        {
            var one = Player(); var two = Player(); Wait(one); Wait(two);
            ulong revision = two.State.Revision;
            one.Step(Settings, Vector3.zero, true, false, false, true, Dt);
            Assert.That(one.State.Status, Is.EqualTo(CamouflageStatus.Exposed));
            Assert.That(one.State.Lock, Is.EqualTo(1));
            Assert.That(two.State.Lock, Is.Zero);
            Assert.That(two.State.Revision, Is.EqualTo(revision));
        }

        [Test] public void DownedOrInactiveIsImmediatelyOutsideAndDoesNotAccumulateTime()
        {
            var player = Player(); Wait(player); ulong revision = player.State.Revision;
            Assert.That(player.Observe(1, 2, false), Is.True);
            Wait(player, 200, new Vector3(500, 0, 500));
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Outside));
            Assert.That(player.State.Inside, Is.Zero);
            Assert.That(player.State.Revision, Is.EqualTo(revision + 1));
            Assert.That(player.Observe(1, 2, false), Is.False, "Repetir el cierre no crea revisiones.");
        }

        [TestCase(false), TestCase(true)]
        public void RespawnAndWorldRestoreDiscardTimersAndTeleportVelocity(bool worldRestore)
        {
            var player = Player(); Wait(player);
            player.Step(Settings, Vector3.zero, true, false, false, true, Dt);
            ulong revision = player.State.Revision;
            player.Observe(worldRestore ? 2UL : 1UL, worldRestore ? 1 : 2, true);
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Outside));
            Assert.That(player.State.Lock, Is.Zero);
            Assert.That(player.State.Revision, Is.EqualTo(revision + 1));
            var destination = new Vector3(1000, 100, -1000);
            Wait(player, 49, destination);
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Exposed));
            Wait(player, 1, destination);
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged), "El teletransporte no añade un tick de velocidad falsa.");
        }

        [Test] public void ReactivationDiscardsTheInactivePoseAndStartsAFullSecond()
        {
            var player = Player(); Wait(player); player.Observe(1, 1, false);
            Wait(player, 100, new Vector3(-500, 0, 0));
            player.Observe(1, 1, true);
            Wait(player, 49, new Vector3(500, 0, 0));
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Exposed));
            Wait(player, 1, new Vector3(500, 0, 0));
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged));
        }

        [Test] public void ObservingTheSameContextAfterSamplingDoesNotAdvanceOrResetIt()
        {
            var player = Player(); Wait(player, 49); var before = player.State;
            Assert.That(player.Observe(1, 1, true), Is.False);
            Assert.That(player.State, Is.EqualTo(before));
            Wait(player, 1);
            Assert.That(player.State.Status, Is.EqualTo(CamouflageStatus.Camouflaged));
        }
    }
}
