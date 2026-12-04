using System;
using System.Linq;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.QA;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class D058QaContractTests
    {
        private sealed class Catalog : ICampaignCatalog
        {
            public string CampaignId => "fracture";
            public bool IsValid => true;
            public int Count => 3;
            public float VictoryCountdownSeconds => 5;
            public RestartDuringCountdown RestartDuringCountdown => RestartDuringCountdown.RestartsLevel;
            public bool LegacyPaths;
            public CampaignLevel GetLevel(int i) => new CampaignLevel((LevelId)(i + 1), "level",
                LegacyPaths ? "Assets/Legacy.unity" : D058QaContract.ScenePath((LevelId)(i + 1)), i == 2, true);
            public int IndexOf(LevelId level) => (int)level - 1;
        }
        private static string[] Args(params string[] extra) => new[] { CampaignQaCommandLine.CampaignFlag, "new", "b8-room",
            CampaignQaCommandLine.ProgressFlag, "fracture.qa.campaign.D058.test.Host" }.Concat(extra).ToArray();

        [Test] public void FullCandidateSignatureIsPinnedIndependentlyOfSceneReadiness()
        {
            var profile = D058QaContract.ExpectedProfile();
            Assert.That(profile.Signature, Is.EqualTo(14871994734543819015UL));
            Assert.That(D058QaContract.ProfileReady(profile), Is.True);
            Assert.That(D058QaContract.ProfileReady(CampaignFeatureProfile.Legacy), Is.False);
            Assert.That(D058QaContract.ProfileReady(null), Is.False);
        }
        [TestCase(0)] [TestCase(39)] [TestCase(55)] [TestCase(63)]
        public void PartialProfilesNeverPassTheFullCandidateContract(int systems)
        {
            var expected = D058QaContract.ExpectedProfile();
            Assert.That(D058QaContract.ProfileReady(new CampaignFeatureProfile("D058.1", (CampaignSystems)systems, expected.Catalogs)), Is.False);
        }
        [TestCase("parts")] [TestCase("recipes")] [TestCase("shared-rules")]
        [TestCase("health")] [TestCase("grenades")] [TestCase("camouflage")]
        public void EveryCatalogSignatureMatters(string id)
        {
            var expected = D058QaContract.ExpectedProfile();
            var stamps = expected.Catalogs.Select(s => s.Id == id ? new CampaignCatalogStamp(id, s.Signature + 1) : s).ToArray();
            Assert.That(D058QaContract.ProfileReady(new CampaignFeatureProfile("D058.1", (CampaignSystems)127, stamps)), Is.False);
        }
        [Test] public void CatalogMustNameTheD058AssetProtocolAndAllThreeScenePaths()
        {
            var c = new Catalog();
            Assert.That(D058QaContract.CatalogReady(c, "Campana_D058", D058QaContract.NetworkVersion), Is.True);
            Assert.That(D058QaContract.CatalogReady(c, "Campana", D058QaContract.NetworkVersion), Is.False);
            Assert.That(D058QaContract.CatalogReady(c, "Campana_D058", "D058.1-B6.1"), Is.False);
            c.LegacyPaths = true;
            Assert.That(D058QaContract.CatalogReady(c, "Campana_D058", D058QaContract.NetworkVersion), Is.False);
        }
        [Test] public void InitialInventoryRequiresAllIdentitiesStatesGenerationsAndBanks()
        {
            var initial = WeaponInventoryRules.CreateInitial(D058EquipmentTestData.Catalog());
            Assert.That(D058QaContract.InitialInventory(initial), Is.True);
            foreach (var part in initial.Parts)
            {
                foreach (var changed in new[] {new WeaponPartSnapshot(part.Id, 2, part.State),
                    new WeaponPartSnapshot(part.Id, 1, WeaponPartState.Collected), new WeaponPartSnapshot(part.Id, 1, part.State, 1)})
                {
                    var parts = initial.Parts.Select(p => p.Id == part.Id ? changed : p).ToArray();
                    Assert.That(D058QaContract.InitialInventory(new WeaponInventorySnapshot(0, InstalledWeapons.None, parts)), Is.False);
                }
            }
            Assert.That(D058QaContract.InitialInventory(new WeaponInventorySnapshot(0, InstalledWeapons.None, initial.Parts.Skip(1).ToArray())), Is.False);
        }
        [Test] public void LegacyCommandLineHasNoD058SideEffects()
        {
            var qa = new CampaignQaCommandLine(Args());
            Assert.That(qa.IsValid, Is.True); Assert.That(qa.Profile, Is.EqualTo("Legacy"));
            Assert.That(qa.SavePrefix, Is.Null); Assert.That(qa.Offline, Is.False);
        }
        [Test] public void ExplicitD058UsesAnIsolatedPersistentNamespacePerRoleAndTrial()
        {
            var h = new CampaignQaCommandLine(Args(CampaignQaCommandLine.ProfileFlag, "D058"));
            var args = Args(CampaignQaCommandLine.ProfileFlag, "D058"); args[4] += ".Client";
            var c = new CampaignQaCommandLine(args);
            Assert.That(h.IsValid && c.IsValid, Is.True);
            Assert.That(h.SavePrefix, Does.StartWith("fracture.campaign.save.v2.qa.D058."));
            Assert.That(h.SavePrefix, Is.Not.EqualTo(c.SavePrefix));
            Assert.That(h.SavePrefix.Length, Is.LessThanOrEqualTo(70));
            Assert.That(h.SavePrefix, Is.EqualTo(new CampaignQaCommandLine(Args(CampaignQaCommandLine.ProfileFlag, "D058")).SavePrefix));
        }
        [TestCase("D058", true)] [TestCase("Legacy", false)] [TestCase("d058", false)]
        public void OfflineRequiresTheExplicitSupportedProfile(string profile, bool valid)
        {
            Assert.That(new CampaignQaCommandLine(Args(CampaignQaCommandLine.ProfileFlag, profile,
                CampaignQaCommandLine.OfflineFlag)).IsValid, Is.EqualTo(valid));
        }
        [TestCase("N2")] [TestCase("N3")]
        public void SyntheticSeedsRequireContinueAndNeverPretendToBeNewCampaigns(string level)
        {
            var args = Args(CampaignQaCommandLine.ProfileFlag, "D058", CampaignQaCommandLine.SeedFlag, level);
            Assert.That(new CampaignQaCommandLine(args).IsValid, Is.False);
            args[1] = "continue";
            var qa = new CampaignQaCommandLine(args);
            Assert.That(qa.IsValid, Is.True); Assert.That(qa.SeedLevel.ToString(), Is.EqualTo(level));
            args[1] = "join"; Assert.That(new CampaignQaCommandLine(args).IsValid, Is.False);
        }
        [TestCase("N1")] [TestCase("N4")] [TestCase("2")] [TestCase("n2")]
        public void InvalidSeedsFailClosed(string level)
        {
            var args = Args(CampaignQaCommandLine.ProfileFlag, "D058", CampaignQaCommandLine.SeedFlag, level); args[1] = "continue";
            Assert.That(new CampaignQaCommandLine(args).IsValid, Is.False);
        }
        [TestCase(CampaignQaCommandLine.ControlFlag, "b8.control")]
        [TestCase(CampaignQaCommandLine.QuitAtFlag, "Loading")]
        [TestCase(CampaignQaCommandLine.Q3Flag, "Host:early:8")]
        public void D058NeverReusesLegacyCampaignControls(string flag, string value)
        {
            Assert.That(new CampaignQaCommandLine(Args(CampaignQaCommandLine.ProfileFlag, "D058", flag, value)).IsValid, Is.False);
        }
        [Test] public void LegacyT1CannotCertifyD058AndSmokeFlagsDoNotAccidentallyEnableT1()
        {
            var args = Args(CampaignQaCommandLine.ProfileFlag, "D058", CampaignQaCommandLine.OfflineFlag);
            Assert.That(EquivalenceArguments.TryParse(args, out _, out string noPlan), Is.False);
            Assert.That(noPlan, Is.Null);
            args = args.Concat(new[] { "-fracture-qa-run", "T1" }).ToArray();
            Assert.That(EquivalenceArguments.TryParse(args, out _, out string rejected), Is.False);
            Assert.That(rejected, Does.Contain("prólogo de jefe"));
            Assert.That(new CampaignQaCommandLine(args).IsValid, Is.False);
        }
        [Test] public void ReorderedReplicaWithEqualPartCountCannotOverwriteNewerBanksAndGenerations()
        {
            var catalog = D058EquipmentTestData.Catalog(); var replica = new WeaponInventoryReplica(catalog, 58);
            var original = WeaponInventoryRules.CreateInitial(catalog);
            var moved = original.Parts.Select(p => new WeaponPartSnapshot(p.Id, 2, p.State, 1)).ToArray();
            var current = new WeaponInventorySnapshot(5, InstalledWeapons.None, moved);
            Assert.That(replica.TryApply(58, 7, current), Is.True);
            Assert.That(replica.TryApply(58, 7, new WeaponInventorySnapshot(4, InstalledWeapons.None, original.Parts)), Is.False);
            Assert.That(replica.Snapshot.Parts.Length, Is.EqualTo(9));
            Assert.That(replica.Snapshot.Parts[0].Generation, Is.EqualTo(2));
            Assert.That(replica.Snapshot.Parts[0].LocationId, Is.EqualTo(1));
        }
    }
}
