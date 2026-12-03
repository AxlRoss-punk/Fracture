using System;
using System.Globalization;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    internal static class D058TestData
    {
        public static CampaignCatalogStamp[] Stamps() => new[]
        {
            new CampaignCatalogStamp("parts", 91), new CampaignCatalogStamp("recipes", 31),
            new CampaignCatalogStamp("shared-rules", 81)
        };
        public static CampaignFeatureProfile Profile(CampaignSystems systems = CampaignSystems.None)
            => new CampaignFeatureProfile("D058.1", systems, Stamps());
    }
    public sealed class CampaignFeatureProfileTests
    {
        [Test]
        public void SignatureIsCanonicalAcrossCatalogOrderingAndCulture()
        {
            var stamps = D058TestData.Stamps();
            var profile = D058TestData.Profile(); Array.Reverse(stamps);
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
                Assert.That(new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps).Signature,
                    Is.EqualTo(profile.Signature));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }
        [Test]
        public void SignatureCoversRulesRecipesContentVersionAndExplicitSystems()
        {
            var original = D058TestData.Profile(); var stamps = D058TestData.Stamps();
            foreach (int index in new[] { 0, 1, 2 })
            {
                var changed = (CampaignCatalogStamp[])stamps.Clone();
                changed[index] = new CampaignCatalogStamp(stamps[index].Id, stamps[index].Signature + 1);
                Assert.That(new CampaignFeatureProfile("D058.1", CampaignSystems.None, changed).Signature,
                    Is.Not.EqualTo(original.Signature));
            }
            Assert.That(D058TestData.Profile(CampaignSystems.Energy).Signature, Is.Not.EqualTo(original.Signature));
            Assert.That(new CampaignFeatureProfile("D058.2", CampaignSystems.None, stamps).Signature, Is.Not.EqualTo(original.Signature));
            Assert.That(original.Matches(CampaignRuleset.Legacy, original.Signature), Is.False);
        }
        [Test]
        public void ProfileCopiesBothInputAndReturnedTables()
        {
            var stamps = D058TestData.Stamps(); var profile = new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps);
            stamps[0] = default; var copy = profile.Catalogs; copy[0] = default;
            Assert.That(profile.Catalogs[0].Signature, Is.EqualTo(91UL));
            Assert.That(profile.PartCapacity, Is.EqualTo(9)); Assert.That(profile.WeaponCapacity, Is.EqualTo(3));
            Assert.That(profile.GrenadeCapacity, Is.EqualTo(1)); Assert.That(profile.PlayerCapacity, Is.EqualTo(2));
            Assert.That(profile.MilestoneCapacity, Is.EqualTo(8));
        }
        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void D058CannotStartWithoutEachRequiredCatalog(int absent)
        {
            var stamps = D058TestData.Stamps(); stamps[absent] = new CampaignCatalogStamp("other", 1);
            Assert.Throws<ArgumentException>(() => new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps));
        }
        [Test]
        public void D058RejectsNullZeroDuplicateUnknownSystemAndWrongCapacity()
        {
            Assert.Throws<ArgumentException>(() => new CampaignFeatureProfile("", CampaignSystems.None, D058TestData.Stamps()));
            Assert.Throws<ArgumentException>(() => new CampaignFeatureProfile("D058.1", CampaignSystems.None, null));
            var stamps = D058TestData.Stamps(); stamps[0] = new CampaignCatalogStamp("parts", 0);
            Assert.Throws<ArgumentException>(() => new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps));
            stamps[0] = stamps[1];
            Assert.Throws<ArgumentException>(() => new CampaignFeatureProfile("D058.1", CampaignSystems.None, stamps));
            Assert.Throws<ArgumentException>(() => D058TestData.Profile((CampaignSystems)128));
            Assert.Throws<ArgumentException>(() => new CampaignFeatureProfile("D058.1", CampaignSystems.None, D058TestData.Stamps(), parts: 12));
        }
        [Test]
        public void LegacyKeepsUnrestrictedDefaultAndDoesNotActivateAnyNewSystem()
        {
            Assert.That(CampaignFeatureProfile.Legacy.Ruleset, Is.EqualTo(CampaignRuleset.Legacy));
            Assert.That(CampaignFeatureProfile.Legacy.Systems, Is.EqualTo(CampaignSystems.None));
            Assert.That(CampaignFeatureProfile.Legacy.Signature, Is.Zero);
            Assert.That(default(AbilityPermissionPolicy).Allows(AbilityKind.Wind), Is.True);
            Assert.That(new AbilityPermissionPolicy(default(AbilityPermissionSnapshot)).Allows(AbilityKind.Push), Is.False);
        }
    }
}
