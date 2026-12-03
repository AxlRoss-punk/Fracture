using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/D058/Weapon Recipes")]
    public sealed class WeaponRecipeData : ScriptableObject
    {
        [Serializable]
        public sealed class RecipeEntry
        {
            public WeaponKind Weapon;
            public LevelId Level;
            public long[] Parts;
        }
        [SerializeField] private RecipeEntry[] _recipes =
        {
            new RecipeEntry { Weapon = WeaponKind.KineticGravity, Level = LevelId.N1, Parts = new long[] { 1001, 1002, 1003 } },
            new RecipeEntry { Weapon = WeaponKind.Magnetic, Level = LevelId.N2, Parts = new long[] { 2001, 2002, 2003 } },
            new RecipeEntry { Weapon = WeaponKind.Wind, Level = LevelId.N3, Parts = new long[] { 3001, 3002, 3003 } }
        };
        public WeaponRecipeCatalog CreateCatalog()
        {
            if (_recipes == null) throw new ArgumentException("Faltan recetas.");
            var recipes = new WeaponRecipeDefinition[_recipes.Length];
            for (int i = 0; i < recipes.Length; ++i)
            {
                var row = _recipes[i];
                if (row == null || row.Parts == null) throw new ArgumentException("Fila de receta vacía.");
                var ids = new ulong[row.Parts.Length];
                for (int j = 0; j < ids.Length; ++j)
                {
                    if (row.Parts[j] <= 0) throw new ArgumentException("ID de parte inválido.");
                    ids[j] = (ulong)row.Parts[j];
                }
                recipes[i] = new WeaponRecipeDefinition(row.Weapon, row.Level, ids);
            }
            return new WeaponRecipeCatalog(recipes);
        }
    }
}
