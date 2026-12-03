using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Preparación QA con colocaciones artificiales y recogida por E normal.
    /// No valida el recorrido de D-053. Solo una foto vigente de la autoridad abre el guion.</summary>
    public sealed class EquivalenceDevicePrologue
    {
        public const ulong FirstPiece = 1001, SecondPiece = 1002;
        // Presupuesto de preparación QA, independiente de las ventanas y tolerancias del caso.
        public const double Timeout = 45;
        public bool Collector { get; }
        public LevelId Level { get; }
        // Los bancos b/c solo usan Empuje y Gravedad, heredados de N1 en N2/N3.
        public ulong[] PickupIds => Level == LevelId.N1 ? new[] { FirstPiece, SecondPiece } : Array.Empty<ulong>();
        public bool Ready { get; private set; }
        public string Failure { get; private set; }
        public ulong Target { get; private set; }
        public double Elapsed { get; private set; }
        public bool Interact { get; private set; }
        private double _started = double.NaN;
        private bool _atPickup;
        private bool _placed;
        private ulong _placedTarget;

        public EquivalenceDevicePrologue(bool collector, LevelId level = LevelId.N1)
        {
            if (level != LevelId.N1 && level != LevelId.N2 && level != LevelId.N3)
                throw new ArgumentOutOfRangeException(nameof(level));
            Collector = collector; Level = level;
        }

        public static bool Confirmed(in DeviceAssemblySnapshot state, LevelId level = LevelId.N1) => state.Epoch != 0
            && state.BlockingEnabled && state.Catalog != null && state.Level == level && state.Catalog.HasLevel(level)
            && state.HasPiece(FirstPiece) && state.HasPiece(SecondPiece) && state.IsLevelAssembled(LevelId.N1)
            && state.Allows(AbilityKind.Push) && state.Allows(AbilityKind.Gravity);

        /// <summary>La entrada inicial no tiene época. Tampoco cuenta ocultar un Visual ni mantener E.</summary>
        public string Observe(in DeviceAssemblySnapshot state, in SimulationStep step, bool arrived)
        {
            if (Ready || Failure != null) return null;
            bool first = double.IsNaN(_started);
            if (first) _started = step.Time;
            Elapsed = Math.Max(0, step.Time - _started);
            Interact = false;
            if (Elapsed + 1e-7 >= Timeout) { Failure = "timeout_dispositivo"; return "timeout"; }
            if (Confirmed(state, Level)) { Ready = true; Target = 0; return "ready"; }
            ulong next = !Collector || Level != LevelId.N1 || state.Level != Level
                || state.Epoch == 0 || state.Catalog == null ? 0
                : !state.HasPiece(FirstPiece) ? FirstPiece : !state.HasPiece(SecondPiece) ? SecondPiece : 0;
            bool changed = Target != next || first;
            if (changed) _atPickup = false;
            else if (arrived) _atPickup = true;
            Target = next;
            // Tras llegar se mantiene E sin volver a caminar. En -Teleport el host puede
            // empezar C1 antes de que el cliente reciba la foto que confirma la segunda pieza.
            Interact = Target != 0 && _atPickup;
            return changed ? "waiting" : null;
        }

        /// <summary>La autoridad consume una colocación por pieza y una vuelta al refugio al confirmar.
        /// Los polls de entrada y los proxies no deben consumir estas órdenes.</summary>
        public bool TryTakePlacement(out ulong pickup)
        {
            pickup = 0;
            if (!Collector || Level != LevelId.N1 || (!Ready && Target == 0)) return false;
            ulong next = Ready ? 0 : Target;
            if ((!_placed && next == 0) || (_placed && _placedTarget == next)) return false;
            _placed = true; _placedTarget = next; pickup = next;
            return true;
        }

        // Coordenadas de pies respecto del apoyo estático de la pieza, no de su collider alto.
        // A: sobre Plataforma_A; B: dentro de SalaB, al este del recogible (el sur es una pared).
        public static Vector3 PreparationFeet(ulong pickup, Vector3 support) => pickup == FirstPiece
            ? support + Vector3.back * 1.2f : pickup == SecondPiece ? support + Vector3.right * 1.2f
            : throw new ArgumentOutOfRangeException(nameof(pickup));
        public static Vector3 PreparationExit(bool peer) => new Vector3(peer ? 2 : -2, 0, 3);
        public static bool Arrived(Vector3 feet, Vector3 destination) =>
            EquivalenceContinuousRoute.Horizontal(destination - feet) <= .08f && Math.Abs(destination.y - feet.y) <= .18f;
    }
}
