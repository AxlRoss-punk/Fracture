using System;
using System.Collections.Generic;

namespace Fracture.Contracts
{
    /// <summary>Receta inmutable. Los permisos son requisitos, nunca recompensas de las partes.</summary>
    public sealed class WeaponRecipeDefinition
    {
        public WeaponKind Weapon { get; }
        public LevelId Level { get; }
        public AbilityPermissionMask RequiredPermissions { get; }
        private readonly ulong[] _parts;
        public ulong[] Parts => (ulong[])_parts.Clone();
        public WeaponRecipeDefinition(WeaponKind weapon, LevelId level, ulong[] parts)
        {
            if (weapon < WeaponKind.KineticGravity || weapon > WeaponKind.Wind
                || (int)level != (int)weapon || parts == null || parts.Length != 3)
                throw new ArgumentException("Receta D-058 inválida.");
            _parts = (ulong[])parts.Clone(); Array.Sort(_parts);
            for (int i = 0; i < 3; ++i)
                if (_parts[i] != (ulong)((int)level * 1000 + i + 1))
                    throw new ArgumentException("La receta debe conservar las tres identidades del nivel.");
            Weapon = weapon; Level = level;
            RequiredPermissions = weapon == WeaponKind.KineticGravity
                ? AbilityPermissionMask.Push | AbilityPermissionMask.Gravity
                : weapon == WeaponKind.Magnetic ? AbilityPermissionMask.Magnetism : AbilityPermissionMask.Wind;
        }
        public bool Contains(ulong id) => Array.IndexOf(_parts, id) >= 0;
        public bool HasPermission(AbilityPermissionSnapshot permissions)
            => (permissions.Granted & RequiredPermissions) == RequiredPermissions;
        public bool Supports(AbilityKind ability)
            => Weapon == ForAbility(ability) && ability != AbilityKind.None;
        public static WeaponKind ForAbility(AbilityKind ability)
        {
            switch (ability)
            {
                case AbilityKind.Push: case AbilityKind.Gravity: return WeaponKind.KineticGravity;
                case AbilityKind.Magnetism: return WeaponKind.Magnetic;
                case AbilityKind.Wind: return WeaponKind.Wind;
                default: return WeaponKind.Base;
            }
        }
        public static InstalledWeapons Flag(WeaponKind weapon)
            => weapon >= WeaponKind.KineticGravity && weapon <= WeaponKind.Wind
                ? (InstalledWeapons)(1 << ((int)weapon - 1)) : InstalledWeapons.None;
    }

    public sealed class WeaponRecipeCatalog
    {
        private readonly WeaponRecipeDefinition[] _recipes;
        public int Count => _recipes.Length;
        public WeaponRecipeDefinition this[int index] => _recipes[index];
        public ulong Signature { get; }
        public WeaponRecipeCatalog(WeaponRecipeDefinition[] recipes)
        {
            if (recipes == null || recipes.Length != 3) throw new ArgumentException("Se requieren tres recetas.");
            _recipes = (WeaponRecipeDefinition[])recipes.Clone();
            var weapons = new HashSet<WeaponKind>(); var ids = new HashSet<ulong>();
            foreach (var recipe in _recipes)
            {
                if (recipe == null || !weapons.Add(recipe.Weapon)) throw new ArgumentException("Receta ausente o repetida.");
                foreach (ulong id in recipe.Parts) if (!ids.Add(id)) throw new ArgumentException("Parte repetida.");
            }
            Array.Sort(_recipes, (a, b) => a.Weapon.CompareTo(b.Weapon));
            ulong hash = 14695981039346656037UL;
            // Bytes explícitos: independiente de cultura, orden de autoría y plataforma.
            foreach (var recipe in _recipes)
            {
                hash = Hash(hash, (ulong)recipe.Weapon); hash = Hash(hash, (ulong)recipe.Level);
                hash = Hash(hash, (ulong)recipe.RequiredPermissions);
                foreach (ulong id in recipe.Parts) hash = Hash(hash, id);
            }
            Signature = hash == 0 ? 1 : hash;
        }
        public WeaponRecipeDefinition Find(WeaponKind weapon)
        { foreach (var recipe in _recipes) if (recipe.Weapon == weapon) return recipe; return null; }
        public WeaponRecipeDefinition FindPart(ulong id)
        { foreach (var recipe in _recipes) if (recipe.Contains(id)) return recipe; return null; }
        private static ulong Hash(ulong hash, ulong value)
        {
            for (int i = 0; i < 8; ++i) { hash = unchecked((hash ^ (byte)value) * 1099511628211UL); value >>= 8; }
            return hash;
        }
    }
}
