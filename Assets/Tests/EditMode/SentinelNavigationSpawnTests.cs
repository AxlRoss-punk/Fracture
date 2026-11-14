using System.Reflection;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelNavigationSpawnTests
    {
        [TestCase(false), TestCase(true)]
        public void InstalledFusionInterpolatesKinematicHostEvenWithSharedInterpolationFlag(bool disableSharedInterpolation)
        {
            // Verifica el contrato del SDK instalado, sin crear un runner ni simular una conexión.
            System.Type sdk = System.Type.GetType("Fusion.NetworkTransform, Fusion.Runtime", true);
            Assembly assembly = sdk.Assembly;
            object mode = System.Enum.Parse(assembly.GetType("Fusion.SimulationModes", true), "Host");
            object topology = System.Enum.Parse(assembly.GetType("Fusion.Topologies", true), "ClientServer");
            object gameMode = System.Enum.Parse(assembly.GetType("Fusion.GameMode", true), "Host");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Assert.That(sdk.GetMethod("CanInterpolateCheckModeAndDisabled", flags).Invoke(null,
                new[] { mode, (object)disableSharedInterpolation, topology, true, gameMode }), Is.True);
            Assert.That(sdk.GetMethod("CanInterpolateCheckForecastAndBody", flags).Invoke(null,
                new object[] { true, true, true, true }), Is.True);
        }
    }
}
