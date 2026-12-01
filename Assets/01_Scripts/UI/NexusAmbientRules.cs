using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Paleta y animación local: no deduce eventos de un historial ni modifica el encuentro.</summary>
    public static class NexusAmbientRules
    {
        public const float ImpactDuration = .4f;

        public static Color TargetColor(NexusPhase phase)
        {
            switch (phase)
            {
                case NexusPhase.F2: return new Color(90f / 255f, 20f / 255f, 24f / 255f);
                case NexusPhase.Stopped: return new Color(58f / 255f, 61f / 255f, 68f / 255f);
                case NexusPhase.Transition: return Scale(new Color(107f / 255f, 79f / 255f, 160f / 255f), .45f);
                default: return new Color(107f / 255f, 79f / 255f, 160f / 255f);
            }
        }

        public static bool IsNewImpact(bool hasPrevious, NexusSnapshot previous, NexusSnapshot current)
            => hasPrevious && previous.Epoch == current.Epoch && current.Impacts > previous.Impacts;

        /// <summary>Edad negativa (o infinita): no hay pulso. La cola llega suavemente a cero.</summary>
        public static float ImpactPulse(float age)
            => age < 0f || age >= ImpactDuration ? 0f : .5f + .5f * Mathf.Cos(age / ImpactDuration * Mathf.PI);

        public static float StunFactor(bool stunned, float time)
            // 2 Hz: por debajo del umbral de destellos de 3 por segundo (accesibilidad fotosensible).
            => stunned ? .35f + .65f * (.5f + .5f * Mathf.Cos(time * 2f * 2f * Mathf.PI)) : 1f;

        public static float PhaseEmission(NexusPhase phase, float time)
        {
            switch (phase)
            {
                case NexusPhase.Stopped: return 0f;
                case NexusPhase.Transition: return .18f + .06f * Mathf.Sin(time * 2f * Mathf.PI / 3f);
                case NexusPhase.F2: return 1.2f;
                default: return .5f;
            }
        }

        public static bool RingVisible(NexusPhase phase) => phase == NexusPhase.F1 || phase == NexusPhase.F2;

        public static void Evaluate(NexusSnapshot state, float time, float impactAge,
            out Color baseColor, out Color emissionColor)
        {
            Color target = TargetColor(state.Phase);
            if (state.Phase == NexusPhase.Stopped)
            { baseColor = target; emissionColor = Color.black; return; }
            float pulse = ImpactPulse(impactAge);
            float flicker = StunFactor(state.Stunned, time);
            baseColor = Scale(target, flicker * (1f + .15f * pulse));
            // Emisión acotada: conserva el matiz ambiental, sin blanco ni colores de alerta.
            emissionColor = Scale(target, flicker * (PhaseEmission(state.Phase, time) + .35f * pulse));
        }

        private static Color Scale(Color color, float factor)
            => new Color(color.r * factor, color.g * factor, color.b * factor, color.a);
    }
}
