using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    [DisallowMultipleComponent]
    public sealed class RaycastInteractionWorld : MonoBehaviour, IInteractionWorld
    {
        [Tooltip("Incluir estabilizadores, paredes, cajas y Centinela. Excluir Jugador y triggers.")]
        [SerializeField] private LayerMask _occlusionMask = ~0;
        public bool IsConfigured => _occlusionMask.value != 0;

        public InteractionQueryResult Query(in InteractionQuery query)
        {
            if (!isActiveAndEnabled || !IsConfigured || query.Range <= 0f
                || query.Direction.sqrMagnitude < 0.5f)
                return default;
            // Un solo rayo: el primer sólido manda. Ir más allá distingue fuera de alcance.
            if (!UnityEngine.Physics.Raycast(query.Origin, query.Direction, out RaycastHit hit,
                Mathf.Infinity, _occlusionMask, QueryTriggerInteraction.Ignore))
                return default;
            IInteractable target = hit.collider.GetComponentInParent<IInteractable>();
            if (target == null || !target.Id.IsValid
                || (target is Behaviour behaviour && !behaviour.isActiveAndEnabled))
                return new InteractionQueryResult(InteractionQueryReason.Blocked,
                    point: hit.point, distance: hit.distance);
            if (hit.distance > query.Range)
                return new InteractionQueryResult(InteractionQueryReason.OutOfRange,
                    point: hit.point, distance: hit.distance);
            return new InteractionQueryResult(InteractionQueryReason.Valid, target, hit.point, hit.distance);
        }
    }
}
