using System;
using Fracture.Contracts;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignActionContextTests
    {
        [TestCase(2UL, 3UL, 1UL, 5UL, 7UL, 9UL, true)]
        [TestCase(1UL, 3UL, 1UL, 5UL, 7UL, 9UL, false)]
        [TestCase(2UL, 2UL, 1UL, 5UL, 7UL, 9UL, false)]
        [TestCase(2UL, 3UL, 2UL, 5UL, 7UL, 9UL, false)]
        [TestCase(2UL, 3UL, 1UL, 4UL, 7UL, 9UL, false)]
        [TestCase(2UL, 3UL, 1UL, 5UL, 8UL, 9UL, false)]
        [TestCase(2UL, 3UL, 1UL, 5UL, 7UL, 8UL, false)]
        public void ContextRejectsAnotherRunEpochPlayerLifeTargetOrTargetGeneration(
            ulong run, ulong epoch, ulong player, ulong generation, ulong target, ulong targetGeneration, bool accepted)
        {
            var context = new CampaignActionContext(run, epoch, new CommandId(new PlayerId(player), 1, generation),
                new EntityId(target), targetGeneration);
            Assert.That(context.Matches(2, 3, new PlayerId(1), 5, new EntityId(7), 9), Is.EqualTo(accepted));
        }
        [TestCase(0UL, 1UL, 1UL, 1UL)] [TestCase(1UL, 0UL, 1UL, 1UL)]
        [TestCase(1UL, 1UL, 0UL, 1UL)] [TestCase(1UL, 1UL, 1UL, 0UL)]
        public void MissingScopeSequenceOrLifeIsInvalid(ulong run, ulong epoch, ulong sequence, ulong generation)
            => Assert.That(new CampaignActionContext(run, epoch, new CommandId(new PlayerId(1), sequence, generation)).IsValid, Is.False);
        [Test]
        public void TargetRequiresItsGenerationAndTargetlessActionsCannotSmuggleOne()
        {
            var id = new CommandId(new PlayerId(1), 1, 1);
            Assert.That(new CampaignActionContext(1, 1, id, new EntityId(7)).IsValid, Is.False);
            Assert.That(new CampaignActionContext(1, 1, id, targetGeneration: 1).IsValid, Is.False);
            Assert.That(new CampaignActionContext(1, 1, id).IsValid, Is.True);
        }
        [Test]
        public void RunKeyFollowsTheExistingCampaignIdentityAcrossSceneLoads()
        {
            var run = Guid.Parse("00112233-4455-6677-8899-aabbccddeeff");
            Assert.That(CampaignActionContext.RunKey(run), Is.EqualTo(CampaignActionContext.RunKey(Guid.Parse(run.ToString()))));
            Assert.That(CampaignActionContext.RunKey(run), Is.Not.Zero);
            Assert.That(CampaignActionContext.RunKey(Guid.Empty), Is.Zero);
            Assert.That(CampaignActionContext.RunKey(Guid.NewGuid()), Is.Not.EqualTo(CampaignActionContext.RunKey(run)));
        }
    }
}
