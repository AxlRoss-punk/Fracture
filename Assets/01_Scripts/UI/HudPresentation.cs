using System;
using System.Globalization;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Cálculos de presentación; los vencimientos usan el reloj del conductor.</summary>
    public static class HudPresentation
    {
        public static string Objective(MissionSnapshot snapshot)
        {
            if (!snapshot.UsesCollection) return snapshot.IsCompleted ? "Misión completada" : "Estabilizadores " + snapshot.ActivatedCount + "/2"
                + (snapshot.ExitOpen ? " — Llega a la salida" : string.Empty);
            var text = new System.Text.StringBuilder(snapshot.IsCompleted ? "Misión completada" : "Objetivos " + snapshot.ActivatedCount + "/" + snapshot.Count);
            for (int i = 0; i < snapshot.Count; ++i)
                text.Append('\n').Append(snapshot[i].IsActivated ? "[x] " : "[ ] ").Append(snapshot[i].Label);
            if (!snapshot.IsCompleted && snapshot.ExitOpen) text.Append("\nLlega a la salida");
            return text.ToString();
        }

        public static string Interaction(string displayName, ObjectiveSnapshot state)
            => !state.Id.IsValid ? string.Empty : state.IsActivated ? "Activado"
                : DeviceAssemblySnapshot.IsPieceObjective(state.Id) ? "E — Recoger " + displayName
                : "Mantén E — " + displayName + " — "
                    + Mathf.FloorToInt(Mathf.Clamp01(state.Progress) * 100f) + "%";

        public static double Remaining(double expiresAt, double now) => Math.Max(0d, expiresAt - now);

        public static string Seconds(double remaining) => remaining > 0d
            ? DecimalSeconds(remaining) : string.Empty;

        // El HUD está en español; conserva la coma aunque el sistema use otra cultura.
        internal static string DecimalSeconds(double seconds)
            => seconds.ToString("F1", CultureInfo.GetCultureInfo("es-ES"));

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
                case ActionReason.AbilityLocked: return "BLOQUEADO — recoge las piezas del dispositivo";
                case ActionReason.InsufficientResource: return "Energía insuficiente";
                default: return string.Empty;
            }
        }

        public static float MessageAlpha(double shownAt, double now, float duration)
            => duration > 0f ? Mathf.Clamp01(1f - (float)((now - shownAt) / duration)) : 0f;
    }
}
