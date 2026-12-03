using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Primer sólido del rayo autoritativo. Un actor solo recibe IStunnable, nunca impulso ni daño.</summary>
    [DisallowMultipleComponent]
    public sealed class BaseShotWorld : MonoBehaviour, IBaseShotWorld
    {
        [SerializeField] private LayerMask _mask = ~0;
        public bool IsConfigured => _mask.value != 0;
        public BaseShotResult Fire(Vector3 origin, Vector3 direction, in BaseShotSettings settings,
            in CampaignActionContext context, in SimulationStep step)
        {
            if (!isActiveAndEnabled || !IsConfigured) return new BaseShotResult(BaseShotReason.Invalid);
            Vector3 end = origin + direction * settings.Range;
            bool stunned = false;
            if (UnityEngine.Physics.Raycast(origin, direction, out var hit, settings.Range, _mask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                var target = hit.collider.GetComponentInParent<IStunnable>();
                if (target != null)
                {
                    var targeted = new CampaignActionContext(context.RunId, context.WorldEpoch, context.Command, target.StunId, target.StunGeneration);
                    // El perfil del actor fija duración e inmunidad; el disparo no puede ampliarlas.
                    stunned = target.TryStun(targeted, step, 0f);
                }
                else
                {
                    var breakable = hit.collider.GetComponentInParent<IBreakableShotTarget>();
                    if (breakable != null)
                    {
                        breakable.TryBaseShot(context);
                        return new BaseShotResult(BaseShotReason.Accepted, end, false);
                    }
                    var body = hit.rigidbody;
                    var manipulable = body ? body.GetComponent<ManipulableBody>() : null;
                    // IManipulationHost incluye enemigos: jamás ceder su pose desde el disparo inicial.
                    if (body && manipulable && manipulable.isActiveAndEnabled && manipulable.Id.IsValid
                        && !body.isKinematic && body.mass > 0 && body.mass <= settings.MaxMass
                        && body.GetComponent<IManipulationHost>() == null)
                    {
                        body.linearVelocity = Vector3.ClampMagnitude(body.linearVelocity + direction * (settings.Impulse / body.mass), settings.MaxSpeed);
                        body.WakeUp();
                    }
                }
            }
            return new BaseShotResult(BaseShotReason.Accepted, end, stunned);
        }
    }
}
