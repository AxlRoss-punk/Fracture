using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Vigila el resultado observable, incluso al cambiar de etapa. Solo aborta el guion QA.</summary>
    public sealed class EquivalenceContinuousOutcome
    {
        public bool Active { get; private set; }
        public string Stage { get; private set; }
        public bool ImpactConfirmed => _confirmedImpact;
        public bool ClearanceConfirmed { get; private set; }
        private double _firedAt;
        private double _transportGrace;
        private ulong _submittedTick, _acceptedTick;
        private bool _accepted, _confirmedImpact;
        private Vector3 _origin, _direction;
        private float _furthest;
        private double _reversedAt = double.NaN;
        private double _clearedSince = double.NaN;
        private double _poseTime = double.NaN;
        private Vector3 _posePosition;
        private Quaternion _poseRotation;
        private bool _poseSettled;

        public void Begin(string stage, double time, Vector3 box, Vector3 feet, Vector3? aimPoint = null,
            double transportGrace = 0, ulong submittedTick = 0)
        {
            Stage = stage; _firedAt = time; _origin = box;
            _transportGrace = transportGrace; _submittedTick = submittedTick;
            _accepted = _confirmedImpact = false;
            ClearanceConfirmed = false;
            _clearedSince = double.NaN;
            _poseTime = double.NaN; _poseSettled = false;
            _direction = (aimPoint ?? box) - feet; _direction.y = 0; _direction.Normalize();
            _furthest = 0; _reversedAt = double.NaN; Active = true;
        }

        /// <summary>Una sola aceptación del último empuje efectivo reinicia su reloj.
        /// Un resultado anterior o duplicado no puede extender la ventana.</summary>
        public void AcceptPush(ulong sourceTick, double time, Vector3 box)
        {
            if (!Active || _accepted || sourceTick < _submittedTick) return;
            _accepted = true; _acceptedTick = sourceTick;
            _firedAt = time; _origin = box; _furthest = 0; _reversedAt = double.NaN;
        }

        /// <summary>El cliente exige causa y caja correctas, posteriores al empuje aceptado.
        /// Un snapshot Neutralized o una caída no acreditan un impacto de esta caja.</summary>
        public void ConfirmImpact(string sentinel, string cause, string impactor, ulong sourceTick)
        {
            if (!Active || !_accepted || sourceTick < _acceptedTick) return;
            if (Stage == "C2_impacto" && sentinel == "S1" && cause == "Impact" && impactor == "C2")
                _confirmedImpact = true;
        }

        /// <summary>El proxy cinemático no publica velocidad de Rigidbody: medir también la pose
        /// observada. Umbrales iguales a la autoridad: 0,1 m/s y 0,1 rad/s.</summary>
        public bool ObserveClearancePose(double time, Vector3 position, Quaternion rotation)
        {
            if (!double.IsNaN(_poseTime) && time <= _poseTime) return _poseSettled;
            double dt = time - _poseTime;
            _poseSettled = !double.IsNaN(_poseTime)
                && (position - _posePosition).sqrMagnitude <= .01 * dt * dt
                && Quaternion.Angle(rotation, _poseRotation) * Mathf.Deg2Rad <= .1 * dt;
            _poseTime = time; _posePosition = position; _poseRotation = rotation;
            return _poseSettled;
        }

        public string Observe(double time, bool downed, bool neutralized, Vector3 box, bool cleared = false, bool settled = false)
        {
            if (downed) return "derribado_en_ruta";
            if (!Active) return null;
            if (Stage == "C3")
            {
                // Un AABB despejado durante el vuelo no acredita la pose final. El rebote
                // y el giro pueden devolver su borde al paso aunque el centro siga al norte.
                if (_accepted && cleared && settled)
                { if (double.IsNaN(_clearedSince)) _clearedSince = time; }
                else _clearedSince = double.NaN;
                if (!double.IsNaN(_clearedSince) && time - _clearedSince + 1e-7 >= .25)
                { ClearanceConfirmed = true; Active = false; return null; }
                // Presupuesto QA para asentarse, no duración/fuerza de una habilidad.
                return time - _firedAt >= 3 + _transportGrace ? "despeje_fallido:C3" : null;
            }
            if (_confirmedImpact || (neutralized && _transportGrace == 0)) { Active = false; return null; }
            float progress = Vector3.Dot(box - _origin, _direction);
            _furthest = Mathf.Max(_furthest, progress);
            // Dejar publicar la neutralización que sigue al contacto, también entre snapshots.
            if (progress < _furthest - .05f)
            { if (double.IsNaN(_reversedAt)) _reversedAt = time; }
            else _reversedAt = double.NaN;
            if ((!double.IsNaN(_reversedAt) && time - _reversedAt >= .08 + _transportGrace)
                || (time - _firedAt >= .5 + _transportGrace && _furthest < .05f)
                || time - _firedAt >= 1.5 + _transportGrace) return "impacto_fallido:" + Stage;
            return null;
        }
    }
}
