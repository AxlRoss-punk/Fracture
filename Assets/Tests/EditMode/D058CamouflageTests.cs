using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class D058CamouflageTests
    {
        [TestCase("Shot", true)] [TestCase("Throw", true)]
        [TestCase("Prepare", false)] [TestCase("Toggle", false)]
        public void MappedFusionActionsBreakCamouflageExactlyLikeOfflineInput(string action, bool breaks)
        {
            var settings = new CamouflageSettings(1, 2, .5f, 2, 1);
            var sampler = new CamouflagePlayerSampler(); sampler.Observe(1, 1, true);
            var mapper = D058TransversalTestData.Mapper();
            mapper.GetType().GetMethod("RegisterAbility").Invoke(mapper, new object[] { AbilityKind.BaseShot });
            CamouflageState offline = default;
            for (int tick = 0; tick < 61; ++tick)
            {
                bool act = tick == 60;
                var frame = new PlayerInputFrame(default, 0, 0, false, false, 0,
                    abilityPressed: act && action == "Shot", selectedAbility: AbilityKind.BaseShot,
                    toggleWeapon: act && action == "Toggle", grenadePreparePressed: act && action == "Prepare",
                    grenadeThrowPressed: act && action == "Throw");
                object input = D058TransversalTestData.Map(mapper, frame);
                offline = CamouflageRules.Step(settings, offline,
                    new CamouflageSample(true, 0, false, frame.AbilityPressed || frame.GrenadeThrowPressed), .02f);
                sampler.Step(settings, Vector3.zero, true,
                    D058TransversalTestData.Button(input, "ButtonSprint"), false,
                    D058TransversalTestData.Button(input, "ButtonFire") || D058TransversalTestData.Button(input, "ButtonGrenadeThrow"), .02f);
                Assert.That(sampler.State, Is.EqualTo(offline), "Paso " + tick);
                if (tick == 59) Assert.That(offline.Status, Is.EqualTo(CamouflageStatus.Camouflaged));
            }
            Assert.That(offline.Status, Is.EqualTo(breaks ? CamouflageStatus.Exposed : CamouflageStatus.Camouflaged));
            Assert.That(CamouflageRules.EffectFor(settings, sampler.State.Status).IsNone, Is.EqualTo(breaks));
        }
    }
}
