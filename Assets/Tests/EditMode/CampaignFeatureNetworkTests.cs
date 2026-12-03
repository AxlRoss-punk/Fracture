using System;
using System.Linq;
using System.Reflection;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    /// <summary>Protocolo puro mediante reflexión, sin depender del assembly Fusion desde el asmdef de EditMode.</summary>
    public sealed class CampaignFeatureNetworkTests
    {
        private static Type Net(string name) => Type.GetType("Fracture.Networking.FusionAdapter." + name + ", Fracture.Networking.Fusion", true);
        private static byte[] Token(CampaignFeatureProfile profile)
            => (byte[])Net("CampaignConnectionToken").GetMethod("CreateWithProfile").Invoke(null, new object[] { null, null, false, profile });
        [Test]
        public void OldTokenSignatureRemainsCallableAndItsBytesRemainUnchanged()
        {
            MethodInfo create = Net("CampaignConnectionToken").GetMethod("Create");
            var old = (byte[])create.Invoke(null, new object[] { null, null, false });
            Assert.That(old, Is.EqualTo(Token(CampaignFeatureProfile.Legacy)));
            using (var sha = System.Security.Cryptography.SHA256.Create())
                Assert.That(old, Is.EqualTo(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes("fracture/fusion-host/campaign/2|False|banco-sin-campana"))));
        }
        [Test]
        public void HostRejectsDifferentProfileRecipesAndLegacyWhileAcceptingReorderedCatalogs()
        {
            var profile = D058TestData.Profile(); var expected = Token(profile);
            var stamps = D058TestData.Stamps(); Array.Reverse(stamps);
            Assert.That(Token(new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps)), Is.EqualTo(expected));
            stamps = D058TestData.Stamps(); stamps[1] = new CampaignCatalogStamp("recipes", 32);
            Assert.That(Token(new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps)), Is.Not.EqualTo(expected));
            Assert.That(Token(CampaignFeatureProfile.Legacy), Is.Not.EqualTo(expected));
            Assert.That(Token(D058TestData.Profile(CampaignSystems.Energy)), Is.Not.EqualTo(expected));
        }
        [TestCase(10UL, 2UL, true)] [TestCase(9UL, 2UL, false)] [TestCase(10UL, 1UL, false)]
        public void HostInputRequiresTheObservedRunEpochAndProfile(ulong run, ulong epoch, bool accepted)
        {
            var type = Net("NetPlayerInput"); object input = Activator.CreateInstance(type);
            type.GetField("RunId").SetValue(input, run); type.GetField("WorldEpoch").SetValue(input, epoch);
            var profile = D058TestData.Profile(); type.GetField("FeatureSignature").SetValue(input, profile.Signature);
            MethodInfo validate = Net("NetWindInputPolicy").GetMethod("MatchesFeatures");
            Assert.That(validate.Invoke(null, new[] { input, profile, (object)10UL, 2UL }), Is.EqualTo(accepted));
            type.GetField("FeatureSignature").SetValue(input, profile.Signature + 1);
            Assert.That(validate.Invoke(null, new[] { input, profile, (object)10UL, 2UL }), Is.False);
            Assert.That(validate.Invoke(null, new[] { input, CampaignFeatureProfile.Legacy, (object)10UL, 2UL }), Is.True);
        }
        [Test]
        public void WorldInvalidationDropsQueuedEdgesAndTheScriptedPollOfThePreviousWorld()
        {
            Type type = Net("NetInputMapper"); object mapper = Activator.CreateInstance(type);
            MethodInfo map = type.GetMethod("MapScripted");
            var fire = new PlayerInputFrame(default, 0, 0, false, false, 0, true, 1, AbilityKind.Push);
            var released = new PlayerInputFrame(default, 0, 0, false, false, 0);
            map.Invoke(mapper, new object[] { fire, true, 1UL, 1 });
            // El segundo flanco queda en cola porque Fusion exige una muestra de liberación entre pulsos.
            map.Invoke(mapper, new object[] { fire, true, 2UL, 1 });
            type.GetMethod("DiscardPendingActions").Invoke(mapper, null);
            object input = map.Invoke(mapper, new object[] { released, true, 2UL, 1 });
            Assert.That(FireButton(input), Is.False);
            Assert.That(FireButton(map.Invoke(mapper, new object[] { released, true, 3UL, 1 })), Is.False);
            Assert.That(FireButton(map.Invoke(mapper, new object[] { fire, true, 4UL, 1 })), Is.True);
            type.GetMethod("DiscardPendingActions").Invoke(mapper, null);
            Assert.That(FireButton(map.Invoke(mapper, new object[] { released, true, 4UL, 1 })), Is.False);
        }
        private static bool FireButton(object input)
        {
            object buttons = input.GetType().GetField("Buttons").GetValue(input);
            return (bool)buttons.GetType().GetMethods().Single(m => m.Name == "IsSet" && !m.IsGenericMethod)
                .Invoke(buttons, new object[] { 2 });
        }
    }
}
