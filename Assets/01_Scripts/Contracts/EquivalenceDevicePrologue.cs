using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.QA
{
    /// <summary>Preparación N1 por entrada normal. Solo una foto vigente de la autoridad abre el guion.</summary>
    public sealed class EquivalenceDevicePrologue
    {
        public const ulong FirstPiece = 1001, SecondPiece = 1002;
        // Presupuesto de preparación QA, independiente de las ventanas y tolerancias del caso.
        public const double Timeout = 45;
        public bool Collector { get; }
        public bool Ready { get; private set; }
        public string Failure { get; private set; }
        public ulong Target { get; private set; }
        public double Elapsed { get; private set; }
        public bool Interact { get; private set; }
        private double _started = double.NaN;
        private bool _atPickup;

        public EquivalenceDevicePrologue(bool collector) { Collector = collector; }

        public static bool Confirmed(in DeviceAssemblySnapshot state) => state.Epoch != 0
            && state.BlockingEnabled && state.Catalog != null && state.Level == LevelId.N1
            && state.HasPiece(FirstPiece) && state.HasPiece(SecondPiece) && state.IsAssembled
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
            if (Confirmed(state)) { Ready = true; Target = 0; return "ready"; }
            ulong next = !Collector || state.Epoch == 0 || state.Catalog == null ? 0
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

        // Aproximación por el sur de los dos recogibles; usa su collider, no el pivote de la raíz.
        public static Vector3 Approach(Vector3 colliderCenter) => new Vector3(colliderCenter.x, 0, colliderCenter.z - 1.7f);
        public static bool Arrived(Vector3 feet, Vector3 destination) =>
            EquivalenceContinuousRoute.Horizontal(destination - feet) <= .08f && Math.Abs(destination.y - feet.y) <= .18f;
    }
}
