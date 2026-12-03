using System.Reflection;
using Fracture.Contracts;
using Fracture.Physics;
using NUnit.Framework;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Tests.EditMode
{
    public sealed class EnvironmentalTrapCompositionTests
    {
        [Test] public void RealAdapterRearmsWithGravityAndVelocitiesRestoredAndRejectsOldGeneration()
        {
            var root = new GameObject("D058 trap adapter"); root.transform.position = Vector3.one * 10000;
            try
            {
                var weight = new GameObject("Weight"); weight.transform.SetParent(root.transform, false);
                var body = weight.AddComponent<Rigidbody>(); body.mass = 10; weight.AddComponent<BoxCollider>();
                var manipulable = weight.AddComponent<ManipulableBody>();
                var pose = new GameObject("Armed pose").transform; pose.SetParent(root.transform, false); pose.localPosition = Vector3.up * 4;
                var clearance = new GameObject("Clearance").AddComponent<BoxCollider>(); clearance.transform.SetParent(pose, false);
                clearance.isTrigger = true; clearance.size = Vector3.one * 1.1f;
                var trap = root.AddComponent<EnvironmentalTrap>();
                void Field(string field, object value) => typeof(EnvironmentalTrap).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(trap, value);
                Field("_id", 50UL); Field("_weightTemplate", manipulable); Field("_armedPose", pose); Field("_clearance", clearance);
                trap.BindAuthority(1, 1, manipulable, () => true);
                var player = new PlayerId(1);
                ValidatedInteraction Input(ulong targetGeneration) => new ValidatedInteraction(player, 1, new SimulationStep(1, .02f, .02), true,
                    context: new CampaignActionContext(1, 1, new CommandId(player, 1, 1), new EntityId(50), targetGeneration));
                Assert.That(trap.TryInteract(Input(1)).Reason, Is.EqualTo(InteractionReason.Activated)); Assert.That(body.isKinematic, Is.False);
                body.position = root.transform.position; body.useGravity = false; body.linearVelocity = Vector3.down * 4; body.angularVelocity = Vector3.one;
                UnityEngine.Physics.SyncTransforms(); trap.CancelInteraction(player, 1);
                Assert.That(trap.TryInteract(Input(2)).Reason, Is.EqualTo(InteractionReason.Activated));
                Assert.That(body.position, Is.EqualTo(pose.position)); Assert.That(body.useGravity && body.isKinematic, Is.True);
                Assert.That(body.linearVelocity, Is.EqualTo(Vector3.zero)); Assert.That(body.angularVelocity, Is.EqualTo(Vector3.zero));
                trap.CancelInteraction(player, 1);
                Assert.That(trap.TryInteract(Input(2)).Reason, Is.EqualTo(InteractionReason.Obsolete)); Assert.That(body.isKinematic, Is.True);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
