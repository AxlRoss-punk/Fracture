using System;
using System.Globalization;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Cálculos de presentación; los vencimientos usan el reloj del conductor.</summary>
    public static class HudPresentation
    {
        public static double Remaining(double expiresAt, double now) => Math.Max(0d, expiresAt - now);

        public static string Seconds(double remaining) => remaining > 0d
            ? remaining.ToString("F1", CultureInfo.InvariantCulture) : string.Empty;

        public static float Fill(double readyAt, double now, float cooldown)
            => cooldown > 0f ? Mathf.Clamp01((float)(Remaining(readyAt, now) / cooldown)) : 0f;

        public static Color ReticleColor(TargetQueryReason reason, Color normal, Color valid)
            => reason == TargetQueryReason.Valid ? valid : normal;

        public static string Message(ActionReason reason)
        {
            switch (reason)
            {
                case ActionReason.Cooldown: return "En recarga";
                case ActionReason.OutOfRange: return "Fuera de alcance";
                case ActionReason.Blocked: return "Bloqueado";
                case ActionReason.ExcessiveMass: return "Demasiado pesado";
                case ActionReason.NoTarget: return "Sin objetivo";
                case ActionReason.MissingCapability: return "No se puede manipular";
                default: return string.Empty;
            }
        }

        public static float MessageAlpha(double shownAt, double now, float duration)
            => duration > 0f ? Mathf.Clamp01(1f - (float)((now - shownAt) / duration)) : 0f;
    }
}
