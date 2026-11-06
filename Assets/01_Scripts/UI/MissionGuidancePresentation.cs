using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    public enum ObjectiveMarkerMode { Objective, Exit }

    public readonly struct ObjectiveMarkerState
    {
        public string Text { get; }
        public Color Color { get; }
        public bool IsVisible => !string.IsNullOrEmpty(Text);
        public ObjectiveMarkerState(string text, Color color) { Text = text; Color = color; }
    }

    public static class MissionGuidancePresentation
    {
        public const string DefaultControls = "WASD mover · Shift correr · Espacio saltar · 1 Empuje · 2 Gravedad · Clic usar · E mantener: activar · R 1,5 s checkpoint / 4 s reiniciar";

        public static string Controls(MissionSnapshot? mission, string text)
            => mission.HasValue && !mission.Value.IsCompleted ? text : string.Empty;

        /// <summary>Sin misión, tras la victoria o con una identidad ajena, no hay marcador.</summary>
        public static ObjectiveMarkerState Marker(MissionSnapshot? mission, ObjectiveMarkerMode mode,
            ObjectiveId objective, string displayName, string inactiveText, string activeText,
            Color inactiveColor, Color activeColor)
        {
            if (!mission.HasValue || mission.Value.IsCompleted) return default;
            MissionSnapshot snapshot = mission.Value;
            bool active;
            if (mode == ObjectiveMarkerMode.Exit) active = snapshot.ExitOpen;
            else
            {
                if (!objective.IsValid) return default;
                ObjectiveSnapshot state = snapshot.First.Id == objective ? snapshot.First : snapshot.Second;
                if (state.Id != objective) return default;
                active = state.IsActivated;
            }
            return new ObjectiveMarkerState(displayName + " — " + (active ? activeText : inactiveText),
                active ? activeColor : inactiveColor);
        }
    }
}
