using System.Reflection;
using Fracture.Contracts;
using Fracture.Missions;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    internal static class MissionTestObjects
    {
        internal static void Set(object target, string field, object value)
            => target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(target, value);

        internal static Checkpoint[] ConfigureCompletion(MissionDirector director, Transform parent)
        {
            var initial = new GameObject("Inicio de prueba");
            initial.transform.SetParent(parent);
            Checkpoint checkpoint = initial.AddComponent<Checkpoint>();
            Set(checkpoint, "_id", new CheckpointId(1));
            Set(checkpoint, "_isInitial", true);
            Set(checkpoint, "_poses", new[] { initial.transform });
            var exit = new GameObject("Volumen de salida de prueba");
            exit.transform.SetParent(parent);
            exit.transform.position = new Vector3(0, 0, 20);
            var volume = exit.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            Set(director, "_exitVolume", volume);
            var checkpoints = new[] { checkpoint };
            Set(director, "_checkpoints", checkpoints);
            return checkpoints;
        }
    }
}
