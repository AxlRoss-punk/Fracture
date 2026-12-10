using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    // D-069: solo la tabla escena → ambiente; nunca crea emisores ni reproduce audio.
    public sealed class SceneAmbienceTests
    {
        [TestCase("N1_Experimento", "Audio/Ambient/AMB_N1")]
        [TestCase("N1_Experimento_D058", "Audio/Ambient/AMB_N1")]
        [TestCase("N2_CampoMagnetico_D058", "Audio/Ambient/AMB_N2")]
        [TestCase("N3_AccesoNucleo_D058", "Audio/Ambient/AMB_N3")]
        [TestCase("Menu_Principal", null)]
        [TestCase("Sandbox_Viento", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void EachCampaignLevelHasItsOwnAmbienceAndOtherScenesHaveNone(string scene, string expected)
        {
            Assert.That(SceneAmbience.AmbientFor(scene), Is.EqualTo(expected));
        }
    }
}
