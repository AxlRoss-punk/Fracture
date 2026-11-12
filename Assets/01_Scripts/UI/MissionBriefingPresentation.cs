using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>El aviso vence una sola vez por sesión, aunque lleguen nuevos snapshots.</summary>
    public sealed class MissionBriefingPresentation
    {
        public const string DefaultText = "Misión: activa los 2 estabilizadores (en cualquier orden) y llega a la salida norte. El Centinela te derriba si te alcanza: evítalo o úsalo contra el entorno";
        private double _expiresAt;
        public bool IsVisible { get; private set; }

        public void Begin(MissionSnapshot? mission, double now, float duration, double elapsed = 0d)
        {
            _expiresAt = now + duration - elapsed;
            IsVisible = mission.HasValue && !mission.Value.IsCompleted && duration > 0f
                && elapsed >= 0d && elapsed < duration;
        }

        public void SetMission(MissionSnapshot snapshot)
        {
            if (snapshot.IsCompleted) Clear();
        }

        public void Render(double now)
        {
            if (now >= _expiresAt) Clear();
        }

        public void Clear() => IsVisible = false;
    }
}
