using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>D-064: estado de resistencia de carrera de un jugador (no se guarda; vuelve llena al reaparecer).</summary>
    public struct PlayerStaminaState
    {
        public float Value;
        public bool Exhausted;
        /// <summary>Segundos que faltan para empezar a recargar tras dejar de correr.</summary>
        public float RegenWait;

        public static PlayerStaminaState Full(PlayerMovementData data)
            => new PlayerStaminaState { Value = data ? data.StaminaMax : 0f, Exhausted = false };
    }

    /// <summary>
    /// D-064: reglas puras compartidas por Offline (PlayerMovementModel) y Fusion (NetPlayer).
    /// Correr gasta; al vaciarse queda agotado hasta recuperar el umbral. Caminar recarga despacio y
    /// estar quieto, rápido, tras un breve retardo; en el aire no recarga (correr en el aire sí gasta, para que
    /// saltar no dé carrera gratis). Devuelve si este paso se corre de verdad (sprint efectivo).
    /// </summary>
    public static class PlayerStaminaRules
    {
        public const float MovingThreshold = .0001f;

        public static bool Step(PlayerMovementData data, ref PlayerStaminaState state, bool sprintHeld,
            Vector2 move, bool grounded, float deltaTime)
        {
            if (!data || !data.UsesStamina) return sprintHeld; // sin límite configurado: carrera libre.
            float max = data.StaminaMax;
            if (!float.IsFinite(state.Value)) state.Value = max;
            if (!float.IsFinite(state.RegenWait) || state.RegenWait < 0f) state.RegenWait = 0f;
            state.Value = Mathf.Clamp(state.Value, 0f, max);
            if (!(deltaTime > 0f) || !float.IsFinite(deltaTime)) return sprintHeld && !state.Exhausted && state.Value > 0f;

            bool moving = move.sqrMagnitude > MovingThreshold;
            bool sprinting = sprintHeld && moving && !state.Exhausted && state.Value > 0f;
            if (sprinting)
            {
                state.Value = Mathf.Max(0f, state.Value - data.SprintDrain * deltaTime);
                if (state.Value <= 0f) state.Exhausted = true;
                state.RegenWait = data.StaminaRegenDelay;
            }
            else if (state.RegenWait > 0f)
                state.RegenWait = Mathf.Max(0f, state.RegenWait - deltaTime);
            else if (grounded)
            {
                state.Value = Mathf.Min(max, state.Value + (moving ? data.WalkRegen : data.IdleRegen) * deltaTime);
                if (state.Exhausted && state.Value >= data.StaminaResumeAt) state.Exhausted = false;
            }
            return sprinting;
        }

        /// <summary>Fracción 0..1 para el HUD.</summary>
        public static float Fraction(PlayerMovementData data, in PlayerStaminaState state)
            => data && data.UsesStamina ? Mathf.Clamp01(state.Value / data.StaminaMax) : 1f;
    }
}
