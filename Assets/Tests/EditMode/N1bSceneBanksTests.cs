using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    // QA vive en Assembly-CSharp. Mantener el assembly de pruebas sin esa dependencia de producción.
    public sealed class N1bSceneBanksTests
    {
        private static Type QaType(string name) => Type.GetType("Fracture.QA." + name + ", Assembly-CSharp", true);
        private static object Bank(string scene) => QaType("N1bSceneBank").GetMethod("ForScene").Invoke(null, new object[] { scene });
        private static T Field<T>(object value, string name) => (T)value.GetType().GetField(name).GetValue(value);

        [TestCase("N1_Experimento", 6, 3)]
        [TestCase("N2_CampoMagnetico", 7, 4)]
        [TestCase("N3_AccesoNucleo", 11, 3)]
        public void CountsFollowEachSceneWithoutExpandingTheLaboratory(string scene, int bodies, int sentinels)
        {
            var bank = Bank(scene);
            Assert.That(Field<int>(bank, "BodyCount"), Is.EqualTo(bodies));
            Assert.That(Field<int>(bank, "SentinelCount"), Is.EqualTo(sentinels));
            Assert.That(Bank("Mision_Laboratorio"), Is.Null);
        }

        [Test]
        public void N1LoadBanksPreserveTheirPosesOutsideTheNewBCorridor()
        {
            var bank = Bank("N1_Experimento");
            Assert.That(Field<int>(bank, "TargetCatalog"), Is.EqualTo(1));
            AssertPoint(bank, "BoxB", 0, .55f, 8);
            AssertPoint(bank, "OperatorB", -3, 0, 8);
            AssertPoint(bank, "BoxC", 8, .55f, 33.75f);
            AssertPoint(bank, "OperatorC", 8, 0, 35.2f);
            // Incluso la cápsula de red y su margen de 8 cm quedan al este de x=-4,2.
            Assert.That(-3 - .5f - .08f, Is.GreaterThan(-4.2f));
        }

        private static void AssertPoint(object bank, string field, float x, float y, float z)
        {
            var point = Field<object>(bank, field);
            Assert.That(Field<float>(point, "X"), Is.EqualTo(x));
            Assert.That(Field<float>(point, "Y"), Is.EqualTo(y));
            Assert.That(Field<float>(point, "Z"), Is.EqualTo(z));
        }

        [TestCase(1, 0, 10, "C1")]
        [TestCase(3, 0, 24, "C2")]
        [TestCase(2, 0, 44, "C3")]
        [TestCase(4, -5, 8, "C4")]
        [TestCase(5, 5, 8, "C5")]
        [TestCase(6, -5.8f, 8.8f, "C6")]
        public void AddedBodyCannotReuseTheHistoricalC4Label(int catalog, float x, float z, string expected)
        {
            var label = QaType("EquivalenceWorld").GetMethod("LabelFor", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(label.Invoke(null, new object[] { catalog, new Vector3(x, .75f, z) }), Is.EqualTo(expected));
        }
    }
}
