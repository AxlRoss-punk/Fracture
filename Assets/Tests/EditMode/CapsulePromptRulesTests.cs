using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    // Prueba manual fc35a23: con energía 100 y escudo 3/3 el aviso decía «E — Recoger» y E no hacía nada.
    public sealed class CapsulePromptRulesTests
    {
        private static PlayerShieldSnapshot Shield(bool available, int charges) => new PlayerShieldSnapshot(available, false, charges, 3, 1);

        [Test]
        public void LlenoSoloConEnergiaMaximaYEscudoSinReparacion()
        {
            Assert.That(CapsulePromptRules.IsFull(100f, 100f, Shield(true, 3)), Is.True);
            Assert.That(CapsulePromptRules.IsFull(100f, 100f, Shield(false, 0)), Is.True, "Sin escudo disponible no repara.");
            Assert.That(CapsulePromptRules.IsFull(100f, 100f, Shield(true, 2)), Is.False, "Repara una carga.");
            Assert.That(CapsulePromptRules.IsFull(99f, 100f, Shield(true, 3)), Is.False, "Aporta energía.");
            Assert.That(CapsulePromptRules.IsFull(0f, 0f, default), Is.False, "Sin capacidad conocida se ofrece la recogida.");
        }
    }
}
