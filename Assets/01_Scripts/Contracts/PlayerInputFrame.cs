using UnityEngine;

namespace Fracture.Contracts
{
    /// <summary>Entrada independiente del dispositivo; orientación absoluta en grados.</summary>
    public readonly struct PlayerInputFrame
    {
        /// <summary>Movimiento local limitado al disco unidad (X lateral, Y frontal).</summary>
        public Vector2 Move { get; }
        /// <summary>Orientación horizontal del cuerpo en grados.</summary>
        public float Yaw { get; }
        /// <summary>Inclinación local de cámara en grados.</summary>
        public float Pitch { get; }
        /// <summary>Carrera mantenida.</summary>
        public bool SprintHeld { get; }
        /// <summary>Flanco de salto que se consume en este paso, incluso en el aire.</summary>
        public bool JumpPressed { get; }
        /// <summary>Secuencia creciente por lector; cero significa ausencia de flancos.</summary>
        public ulong JumpSequence { get; }
        /// <summary>Flanco de uso consumido por el conductor, sin aplicar física en la captura.</summary>
        public bool AbilityPressed { get; }
        /// <summary>Secuencia creciente de uso; se conserva al descartar pendientes.</summary>
        public ulong AbilitySequence { get; }
        public AbilityKind SelectedAbility { get; }
        /// <summary>Botón de interacción mantenido; el tiempo lo cuenta la autoridad.</summary>
        public bool InteractHeld { get; }
        public bool RetryHeld { get; }
        public MagneticPolarity MagneticPolarity { get; }
        public bool MagnetismRemovePressed { get; }
        public bool MagnetismResetPressed { get; }
        public ulong EquipmentSequence { get; }
        public bool ToggleWeapon { get; }
        public bool GrenadePreparePressed { get; }
        public bool GrenadeThrowPressed { get; }
        public bool GrenadeGravity { get; }
        public bool ShieldHeld { get; }

        /// <summary>Crea un frame; yaw y pitch deben ser finitos.</summary>
        public PlayerInputFrame(Vector2 move, float yaw, float pitch, bool sprintHeld,
            bool jumpPressed, ulong jumpSequence, bool abilityPressed = false, ulong abilitySequence = 0,
            AbilityKind selectedAbility = AbilityKind.Push, bool interactHeld = false, bool retryHeld = false,
            MagneticPolarity magneticPolarity = MagneticPolarity.Positive,
            bool magnetismRemovePressed = false, bool magnetismResetPressed = false,
            ulong equipmentSequence = 0, bool toggleWeapon = false,
            bool grenadePreparePressed = false, bool grenadeThrowPressed = false, bool grenadeGravity = false,
            bool shieldHeld = false)
        {
            Move = Vector2.ClampMagnitude(move, 1f);
            Yaw = yaw;
            Pitch = pitch;
            SprintHeld = sprintHeld;
            JumpPressed = jumpPressed;
            JumpSequence = jumpSequence;
            AbilityPressed = abilityPressed;
            AbilitySequence = abilitySequence;
            SelectedAbility = selectedAbility;
            InteractHeld = interactHeld;
            RetryHeld = retryHeld;
            MagneticPolarity = magneticPolarity;
            MagnetismRemovePressed = magnetismRemovePressed;
            MagnetismResetPressed = magnetismResetPressed;
            EquipmentSequence = equipmentSequence; ToggleWeapon = toggleWeapon;
            GrenadePreparePressed = grenadePreparePressed; GrenadeThrowPressed = grenadeThrowPressed; GrenadeGravity = grenadeGravity;
            ShieldHeld = shieldHeld;
        }
        /// <summary>Descarta acciones ofensivas del paso; conserva movimiento e interacción.</summary>
        public PlayerInputFrame WithoutOffense() => new PlayerInputFrame(Move, Yaw, Pitch, SprintHeld,
            JumpPressed, JumpSequence, false, AbilitySequence, SelectedAbility, InteractHeld, RetryHeld,
            MagneticPolarity, false, false, EquipmentSequence, ToggleWeapon, false, false, GrenadeGravity, ShieldHeld);
    }
}
