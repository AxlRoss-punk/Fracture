using System;

namespace Fracture.Contracts
{
    [Flags]
    public enum AbilityPermissionMask { None = 0, Push = 1, Gravity = 2, Magnetism = 4, Wind = 8 }
    public readonly struct AbilityPermissionSnapshot
    {
        public AbilityPermissionMask Granted { get; }
        public ulong Revision { get; }
        public EntityId Origin { get; }
        public AbilityPermissionSnapshot(AbilityPermissionMask granted, ulong revision, EntityId origin = default)
        {
            if ((granted & ~(AbilityPermissionMask)15) != 0) throw new ArgumentException("Permiso desconocido.");
            Granted = granted; Revision = revision; Origin = origin;
        }
        public bool Allows(AbilityKind kind)
        {
            AbilityPermissionMask bit;
            switch (kind)
            {
                case AbilityKind.Push: bit = AbilityPermissionMask.Push; break;
                case AbilityKind.Gravity: bit = AbilityPermissionMask.Gravity; break;
                case AbilityKind.Magnetism: bit = AbilityPermissionMask.Magnetism; break;
                case AbilityKind.Wind: bit = AbilityPermissionMask.Wind; break;
                default: return false;
            }
            return (Granted & bit) != 0;
        }
    }
    public interface IAbilityPermissionSource
    {
        AbilityPermissionSnapshot Permissions { get; }
        event Action<AbilityPermissionSnapshot> PermissionsChanged;
    }
    /// <summary>Puente explícito al perfil anterior. El inventario D-058 no participa en la concesión.</summary>
    public readonly struct AbilityPermissionPolicy
    {
        private readonly bool _explicit;
        private readonly AbilityPermissionSnapshot _permissions;
        private readonly DeviceAssemblySnapshot _legacy;
        public AbilityPermissionPolicy(AbilityPermissionSnapshot permissions)
        { _explicit = true; _permissions = permissions; _legacy = default; }
        public AbilityPermissionPolicy(DeviceAssemblySnapshot legacy)
        { _explicit = false; _permissions = default; _legacy = legacy; }
        public bool Allows(AbilityKind kind) => _explicit ? _permissions.Allows(kind) : _legacy.Allows(kind);
    }
}
