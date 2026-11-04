using System;
using UnityEngine;

namespace Fracture.Contracts
{
    public interface IInteractionWorld
    {
        InteractionQueryResult Query(in InteractionQuery query);
    }

    public readonly struct InteractionQuery
    {
        public Vector3 Origin { get; }
        public Vector3 Direction { get; }
        public float Range { get; }
        public InteractionQuery(Vector3 origin, Vector3 direction, float range)
        {
            if (!Finite(origin.x) || !Finite(origin.y) || !Finite(origin.z)
                || !Finite(direction.sqrMagnitude) || direction.sqrMagnitude < 0.000001f
                || !Finite(range) || range <= 0f)
                throw new ArgumentException("La interacción requiere un rayo finito y alcance positivo.");
            Origin = origin;
            Direction = direction.normalized;
            Range = range;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public enum InteractionQueryReason { NoTarget = 0, Valid, Blocked, OutOfRange }

    public readonly struct InteractionQueryResult
    {
        public InteractionQueryReason Reason { get; }
        public IInteractable Target { get; }
        public Vector3 Point { get; }
        public float Distance { get; }
        public bool IsValid => Reason == InteractionQueryReason.Valid && Target != null && Target.Id.IsValid;
        public InteractionQueryResult(InteractionQueryReason reason, IInteractable target = null,
            Vector3 point = default, float distance = 0f)
        {
            Reason = reason;
            Target = reason == InteractionQueryReason.Valid ? target : null;
            Point = point;
            Distance = distance;
        }
    }
}
