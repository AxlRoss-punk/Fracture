using System;
using System.Globalization;
using Fracture.Contracts;

namespace Fracture.UI
{
    /// <summary>Presentación pura; recibe snapshots/eventos, no lee reglas, entrada ni reloj global.</summary>
    public sealed class WindPresentation
    {
        public bool Available { get; set; }
        public AbilityKind Selected { get; set; }
        public string SelectionLabel { get; set; } = string.Empty;
        public WindPlayerSnapshot State { get; set; }
        public WindReason Result { get; set; } = WindReason.Duplicate;
        public bool InsufficientEnergy { get; set; }
        public double RemainingSeconds => State.ReadyTick > State.Tick
            ? (State.ReadyTick - State.Tick) * (double)State.StepSeconds : 0;
        public string Text => !Available ? string.Empty
            : (Selected == AbilityKind.Wind ? "VIENTO" : SelectionLabel + " Viento")
                + (RemainingSeconds > 0 ? " · Recarga " + RemainingSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s"
                    : InsufficientEnergy ? " · Energía insuficiente" : " · Listo")
                + " · Corrientes " + State.ActiveCurrents + "/" + State.TeamCapacity
                + (Message(Result).Length == 0 ? string.Empty : "\n" + Message(Result));
        public static string Message(WindReason reason)
        {
            switch (reason)
            {
                case WindReason.Accepted: return "Corriente iniciada";
                case WindReason.InsufficientResource: return "Energía insuficiente";
                case WindReason.Unavailable: return "Viento no disponible en esta escena";
                case WindReason.NoTarget: return "Sin objetivo";
                case WindReason.Blocked: return "Bloqueado por geometría";
                case WindReason.OutOfRange: return "Fuera de alcance";
                case WindReason.NotAffectable: return "Objeto no afectable por viento";
                case WindReason.ExcessiveMass: return "Masa excesiva";
                case WindReason.Captured: return "Pieza capturada";
                case WindReason.InvalidDirection: return "Apunta en una dirección horizontal";
                case WindReason.Cooldown: return "Viento recargando";
                case WindReason.PlayerLimit: return "Cupo personal de corrientes ocupado";
                case WindReason.TeamLimit: return "Cupo de corrientes del equipo ocupado";
                case WindReason.ResetInProgress: return "Retorno de piezas en curso";
                case WindReason.Obsolete: return "La pieza o la vida han cambiado; repite el disparo";
                case WindReason.Duplicate: return string.Empty;
                default: return "Solicitud de viento inválida";
            }
        }
    }
}
