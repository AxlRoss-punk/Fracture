using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.AI;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.AI
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent))]
    public sealed class SentinelController : MonoBehaviour
    {
        [SerializeField] private SentinelData _data = null;
        [SerializeField] private Transform[] _patrolPoints = new Transform[0];
        [SerializeField] private Transform[] _targets = new Transform[0];
        [SerializeField] private ulong _entityId = 0;
        private NavMeshAgent _agent;
        private SentinelBrain _brain;
        private Vector3 _lastDestination;
        private double _lastRepathTime;
        private bool _destinationApplied;
        public SentinelState State => _brain != null ? _brain.State : SentinelState.Patrol;
        public EntityId Id => new EntityId(_entityId);
        public int TargetIndex => _brain != null ? _brain.TargetIndex : -1;
        public event Action<SentinelStateChanged> StateChanged;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (!_data || !_data.IsValid || _entityId == 0 || !ValidPoints(_patrolPoints)
                || !ValidTargets(_targets))
            {
                Debug.LogError("SentinelController requiere datos, patrulla, objetivos y EntityId válidos.", this);
                enabled = false;
                return;
            }
            var points = new Vector3[_patrolPoints.Length];
            for (int i = 0; i < points.Length; ++i) points[i] = _patrolPoints[i].position;
            _brain = new SentinelBrain(_data, points);
        }

        /// <summary>Solo el conductor avanza las reglas; NavMeshAgent conserva la escritura de pose offline.</summary>
        public void Simulate(SimulationStep step)
        {
            if (!isActiveAndEnabled || _brain == null) return;
            SentinelPerception perception = SentinelSensor.Sense(transform.position, transform.forward, _targets, _data);
            bool reachedNavigableEnd = _agent.isActiveAndEnabled && _agent.isOnNavMesh
                && !_agent.pathPending && _destinationApplied
                && (_agent.pathStatus != NavMeshPathStatus.PathComplete || !_agent.hasPath)
                && _agent.remainingDistance <= _agent.stoppingDistance + 0.05f;
            _brain.Step(perception, transform.position, step, reachedNavigableEnd);
            ApplyNavigation(step);
            if (_brain.StateChanged)
                StateChanged?.Invoke(new SentinelStateChanged(Id, _brain.PreviousState, _brain.State, step.Tick));
        }

        private void ApplyNavigation(SimulationStep step)
        {
            // La ausencia temporal de NavMesh no debe generar errores de SetDestination cada tick.
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                _destinationApplied = false;
                return;
            }
            _agent.speed = _brain.DesiredSpeed;
            _agent.stoppingDistance = State == SentinelState.Chase ? 1.2f : _data.ArrivalTolerance * 0.5f;
            _agent.isStopped = !_brain.HasDestination;
            if (!_brain.HasDestination) return;
            float movedSquared = (_brain.Destination - _lastDestination).sqrMagnitude;
            bool repath = !_destinationApplied || _brain.StateChanged
                || (State == SentinelState.Chase
                    ? movedSquared > 1f || step.Time - _lastRepathTime >= _data.RepathInterval
                    : movedSquared > 0f);
            if (!repath) return;
            if (_agent.SetDestination(_brain.Destination))
            {
                _lastDestination = _brain.Destination;
                _lastRepathTime = step.Time;
                _destinationApplied = true;
            }
        }

        private static bool ValidPoints(Transform[] points)
        {
            if (points == null || points.Length == 0) return false;
            foreach (Transform point in points) if (!point) return false;
            return true;
        }

        private static bool ValidTargets(Transform[] targets)
        {
            if (targets == null) return false;
            foreach (Transform target in targets) if (!target) return false;
            return true;
        }

        private void OnDisable()
        {
            if (_agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = true;
            _destinationApplied = false;
        }
    }
}
