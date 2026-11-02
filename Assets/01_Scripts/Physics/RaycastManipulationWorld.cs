using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    [DisallowMultipleComponent]
    public sealed class RaycastManipulationWorld : MonoBehaviour, IManipulationWorld
    {
        [Tooltip("Todas las capas sólidas que pueden ocluir, incluidas las de objetivos.")]
        [SerializeField] private LayerMask _solidLayers = ~0;
        [Tooltip("Capas permitidas para el collider alcanzado de un cuerpo manipulable.")]
        [SerializeField] private LayerMask _targetLayers;
        private ManipulationRegistry _registry;

        public void Initialize(ManipulationRegistry registry)
            => _registry = registry ?? throw new ArgumentNullException(nameof(registry));

        public void Release() => _registry = null;

        public ManipulationResult Apply(in ValidatedManipulation manipulation)
        {
            if (!isActiveAndEnabled || _registry == null || !manipulation.Command.IsValid
                || !manipulation.Target.IsValid || manipulation.Query.Range <= 0f
                || manipulation.Query.RequiredCapabilities != ManipulationCapabilities.Push
                || !PositiveFinite(manipulation.Impulse) || !PositiveFinite(manipulation.MaxSpeed)
                || !PositiveFinite(manipulation.MaxMass))
                return new ManipulationResult(ActionReason.Invalid);
            // La geometría o el registro pueden haber cambiado desde Query; no reutilizar su permiso.
            TargetQueryResult current = Query(manipulation.Query);
            if (!current.IsValid)
                return new ManipulationResult(ManipulationResult.FromQuery(current.Reason));
            if (current.TargetId != manipulation.Target || !(current.Target is ManipulableBody body)
                || !body.BelongsTo(_registry))
                return new ManipulationResult(ActionReason.Invalid);
            return body.ApplyPush(manipulation);
        }

        private static bool PositiveFinite(float value)
            => !float.IsNaN(value) && !float.IsInfinity(value) && value > 0f;

        public TargetQueryResult Query(in TargetQuery query)
        {
            if (!isActiveAndEnabled || _registry == null)
                return default;
            if (query.Range <= 0f || query.Direction.sqrMagnitude < 0.5f)
                throw new ArgumentException("La consulta no está inicializada.", nameof(query));

            // Consultar más allá del alcance permite distinguir ausencia de objetivo y distancia.
            // Una sola consulta: jamás saltar una pared para buscar un cuerpo detrás.
            if (!UnityEngine.Physics.Raycast(query.Origin, query.Direction, out RaycastHit hit,
                Mathf.Infinity, _solidLayers.value | _targetLayers.value, QueryTriggerInteraction.Ignore))
                return default;

            Rigidbody attachedBody = hit.collider.attachedRigidbody;
            ManipulableBody body = attachedBody ? attachedBody.GetComponent<ManipulableBody>() : null;
            if (!body || !body.isActiveAndEnabled
                || (_targetLayers.value & (1 << hit.collider.gameObject.layer)) == 0)
                return new TargetQueryResult(TargetQueryReason.BlockedByGeometry,
                    point: hit.point, distance: hit.distance);
            if (hit.distance > query.Range)
                return new TargetQueryResult(TargetQueryReason.OutOfRange,
                    point: hit.point, distance: hit.distance);
            if ((body.Capabilities & query.RequiredCapabilities) != query.RequiredCapabilities)
                return new TargetQueryResult(TargetQueryReason.MissingCapability,
                    point: hit.point, distance: hit.distance);

            // Los cuerpos que aparezcan durante la sesión se registran al ser consultados.
            _registry.Register(body);
            return new TargetQueryResult(TargetQueryReason.Valid, body, hit.point, hit.distance);
        }
    }
}
