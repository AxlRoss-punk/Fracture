using System;
using System.Reflection;
using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    /// <summary>Requiere motor Unity; no ejecutar con el arnés externo de reglas puras.</summary>
    public sealed class WeaponEquipmentDataTests
    {
        [Test]
        public void ScriptableObjectsStartWithApprovedRecipesAndConsumption()
        {
            var recipes = ScriptableObject.CreateInstance<WeaponRecipeData>();
            var profile = ScriptableObject.CreateInstance<WeaponProfileData>();
            try
            {
                Assert.That(recipes.CreateCatalog().Signature, Is.EqualTo(D058EquipmentTestData.Catalog().Signature));
                Assert.That(profile.CreateProfile().ConsumptionMultiplier, Is.EqualTo(0.8f));
            }
            finally { UnityEngine.Object.DestroyImmediate(recipes); UnityEngine.Object.DestroyImmediate(profile); }
        }
        [Test]
        public void MalformedAssetsFailClosedWhenCreatingImmutableValues()
        {
            var recipes = ScriptableObject.CreateInstance<WeaponRecipeData>();
            var profile = ScriptableObject.CreateInstance<WeaponProfileData>();
            try
            {
                typeof(WeaponRecipeData).GetField("_recipes", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(recipes, null);
                typeof(WeaponProfileData).GetField("_consumptionMultiplier", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(profile, float.NaN);
                Assert.Throws<ArgumentException>(() => recipes.CreateCatalog());
                Assert.Throws<ArgumentException>(() => profile.CreateProfile());
            }
            finally { UnityEngine.Object.DestroyImmediate(recipes); UnityEngine.Object.DestroyImmediate(profile); }
        }
    }
}
