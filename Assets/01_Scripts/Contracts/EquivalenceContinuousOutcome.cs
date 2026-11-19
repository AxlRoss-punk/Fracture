using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Vigila el resultado observable, incluso al cambiar de etapa. Solo aborta el guion QA.</summary>
    public sealed class EquivalenceContinuousOutcome
    {
        public bool Active { get; private set; }
        public string Stage { get; private set; }
        public bool ImpactConfirmed => _confirmedImpact;
        private double _firedAt;
        private double _transportGrace;
        private ulong _submittedTick, _acceptedTick;
        private bool _accepted, _confirmedImpact, _preparation;
        private Vector3 _origin, _direction;
        private float _furthest;
        private double _reversedAt = double.NaN;

        public void Begin(string stage, double time, Vector3 box, Vector3 feet, Vector3? aimPoint = null,
            double transportGrace = 0, ulong submittedTick = 0, bool preparation = false)
        {
            Stage = stage; _firedAt = time; _origin = box;
            _transportGrace = transportGrace; _submittedTick = submittedTick;
            _accepted = _confirmedImpact = false;
            _preparation = preparation;
            _direction = (aimPoint ?? box) - feet; _direction.y = 0; _direction.Normalize();
            _furthest = 0; _reversedAt = double.NaN; Active = true;
        }

        /// <summary>Una sola aceptación del último empuje efectivo reinicia su reloj.
        /// El resultado retrasado de la preparación no puede reiniciar la ventana final.</summary>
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
            bool c3 = Stage == "C3";
            if (sentinel == (c3 ? "S2" : "S1") && cause == "Impact" && impactor == (c3 ? "C3" : "C2"))
                _confirmedImpact = true;
        }

        public string Observe(double time, bool downed, bool neutralized, Vector3 box)
        {
            if (downed) return "derribado_en_ruta";
            if (!Active) return null;
            if (_confirmedImpact || (Stage != "C3" && neutralized && _transportGrace == 0)) { Active = false; return null; }
            // La preparación puede neutralizar por sí sola. Escuchar su causa real sin aplicar
            // el guard de rebote/parada del tiro final: la caja aún puede rodar hasta la recarga.
            // El plazo de preparación sigue acotado por C3FollowupPending en la secuencia.
            if (_preparation) return null;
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
