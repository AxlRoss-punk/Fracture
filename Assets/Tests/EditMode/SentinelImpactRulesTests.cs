using System.Reflection;
using Fracture.AI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class SentinelImpactRulesTests
    {
        private SentinelData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<SentinelData>();
            Set("_occluderMask", (LayerMask)1);
        }

        private void Set(string field, object value)
            => typeof(SentinelData).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_data, value);

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_data);

        [TestCase(10f, 3.99f, false)]
        [TestCase(10f, 4f, true)]
        [TestCase(25f, 1.6f, true)]
        [TestCase(60f, 0.99f, false)]
        [TestCase(60f, 1f, true)]
        [TestCase(4f, 100f, false)]
        [TestCase(5f, 8f, true)]
        [TestCase(0f, 100f, false)]
        [TestCase(-10f, -4f, false)]
        [TestCase(float.NaN, 4f, false)]
        [TestCase(float.PositiveInfinity, 4f, false)]
        [TestCase(float.NegativeInfinity, 4f, false)]
        [TestCase(10f, float.NaN, false)]
        [TestCase(10f, float.PositiveInfinity, false)]
        [TestCase(10f, float.NegativeInfinity, false)]
        public void ImpactRequiresEveryInclusiveThreshold(float mass, float speed, bool expected)
            => Assert.That(SentinelImpactRules.IsNeutralizingImpact(mass, speed, _data), Is.EqualTo(expected));

        // Caja en -X; el Centinela en +X. relativeVelocity como en Unity: caja (otro) menos Centinela (este).
        [TestCase(6f, -2f, 6f, TestName = "Frontal_RestaLaVelocidadPropia")]
        [TestCase(6f, 2f, 6f, TestName = "AlcancePorDetras_SumaLaVelocidadPropia")]
        [TestCase(0f, -1.33f, 0f, TestName = "CentinelaContraCajaQuieta_NoAporta")]
        [TestCase(6f, 0f, 6f, TestName = "CentinelaCinematico_CuentaElCierre")]
        [TestCase(0f, 0.6f, 0f, TestName = "SeparacionDeCajaQuieta_NoEsImpacto")]
        [TestCase(1f, 3f, 0f, TestName = "CentinelaSeAlejaMasRapido_NoEsImpacto")]
        public void ImpactorSpeedKeepsVelocitySigns(float boxSpeed, float sentinelSpeed, float expected)
        {
            Vector3 relative = Vector3.right * (boxSpeed - sentinelSpeed);
            Vector3 boxToSentinel = Vector3.right;
            foreach (Vector3 normal in new[] { Vector3.right, Vector3.left })
                Assert.That(SentinelImpactRules.ImpactorNormalSpeed(relative, normal, boxToSentinel,
                    Vector3.right * sentinelSpeed), Is.EqualTo(expected).Within(1e-4f), "normal " + normal);
        }

        [Test]
        public void ImpactorSpeedIgnoresTangentialMotionAndInvalidInput()
        {
            // El Centinela se desliza de lado: no cambia lo que aporta la caja.
            Assert.That(SentinelImpactRules.ImpactorNormalSpeed(new Vector3(6f, 0f, -3f), Vector3.left,
                Vector3.right, new Vector3(0f, 0f, 3f)), Is.EqualTo(6f).Within(1e-4f));
            Assert.That(SentinelImpactRules.ImpactorNormalSpeed(Vector3.right * 6f, Vector3.zero,
                Vector3.right, Vector3.zero), Is.EqualTo(0f));
            Assert.That(SentinelImpactRules.ImpactorNormalSpeed(Vector3.right * float.NaN, Vector3.right,
                Vector3.right, Vector3.zero), Is.EqualTo(0f));
            // Alcance con el Centinela alejándose a 5 m/s: la caja aporta el cierre más esa velocidad.
            Assert.That(SentinelImpactRules.ImpactorNormalSpeed(Vector3.right * 1f, Vector3.right,
                Vector3.right, Vector3.right * 5f), Is.EqualTo(6f).Within(1e-4f));
            // Contraejemplo de la revisión: contacto persistente mientras el Centinela se separa de una caja quieta.
            foreach (Vector3 normal in new[] { Vector3.right, Vector3.left })
                Assert.That(SentinelImpactRules.ImpactorNormalSpeed(Vector3.left * 0.6f, normal,
                    Vector3.right, Vector3.right * 0.6f), Is.EqualTo(0f));
        }

        [Test]
        public void UsesConfiguredThresholdsAndRejectsInvalidOrMissingData()
        {
            Set("_impactMinMass", 20f);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(10f, 10f, _data), Is.False);
            Set("_impactMinSpeed", 2f);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 1.6f, _data), Is.False);
            Set("_impactMinMomentum", 60f);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 2f, _data), Is.False);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 2.4f, _data), Is.True);
            Set("_impactMinMomentum", float.NaN);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 10f, _data), Is.False);
            Assert.That(SentinelImpactRules.IsNeutralizingImpact(25f, 10f, null), Is.False);
        }
    }
}
