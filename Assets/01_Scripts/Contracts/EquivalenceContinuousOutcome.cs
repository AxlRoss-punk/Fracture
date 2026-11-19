using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Vigila el resultado observable, incluso al cambiar de etapa. Solo aborta el guion QA.</summary>
    public sealed class EquivalenceContinuousOutcome
    {
        public bool Active { get; private set; }
        public string Stage { get; private set; }
        private double _firedAt;
        private Vector3 _origin, _direction;
        private float _furthest;
        private double _reversedAt = double.NaN;

        public void Begin(string stage, double time, Vector3 box, Vector3 feet, Vector3? aimPoint = null)
        {
            Stage = stage; _firedAt = time; _origin = box;
            _direction = (aimPoint ?? box) - feet; _direction.y = 0; _direction.Normalize();
            _furthest = 0; _reversedAt = double.NaN; Active = true;
        }

        public string Observe(double time, bool downed, bool neutralized, Vector3 box)
        {
            if (downed) return "derribado_en_ruta";
            if (!Active) return null;
            if (neutralized) { Active = false; return null; }
            float progress = Vector3.Dot(box - _origin, _direction);
            _furthest = Mathf.Max(_furthest, progress);
            // Dejar publicar la neutralización que sigue al contacto, también entre snapshots.
            if (progress < _furthest - .05f)
            { if (double.IsNaN(_reversedAt)) _reversedAt = time; }
            else _reversedAt = double.NaN;
            if ((!double.IsNaN(_reversedAt) && time - _reversedAt >= .08) || (time - _firedAt >= .5 && _furthest < .05f)
                || time - _firedAt >= 1.5) return "impacto_fallido:" + Stage;
            return null;
        }
    }
}
