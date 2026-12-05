using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.AI
{
    /// <summary>Resultado del sensor; VisibleTarget es el índice del objetivo o -1 si no hay visión.</summary>
    public readonly struct SentinelPerception
    {
        public int VisibleTarget { get; }
        public Vector3 TargetPosition { get; }
        public bool InProximity { get; }
        /// <summary>B7: multiplica el tiempo de detección del candidato; 1 sin camuflaje (también el valor por defecto).</summary>
        public float DetectionMultiplier => _detectionMultiplier > 1f ? _detectionMultiplier : 1f;
        private readonly float _detectionMultiplier;
        public SentinelPerception(int visibleTarget, Vector3 targetPosition, bool inProximity, float detectionMultiplier = 1f)
        {
            VisibleTarget = visibleTarget;
            TargetPosition = targetPosition;
            InProximity = inProximity;
            _detectionMultiplier = float.IsFinite(detectionMultiplier) ? detectionMultiplier : 1f;
        }
    }

    /// <summary>Reglas de navegación sin objetos de Unity ni consultas al reloj global.</summary>
    public sealed class SentinelBrain
    {
        private readonly Vector3[] _patrolPoints;
        private readonly float _patrolSpeed, _chaseSpeed, _detectionDelay, _loseSightTime;
        private readonly float _searchDuration, _patrolWaitTime, _arrivalTolerance, _maxTravelTime;
        private int _patrolIndex;
        private int _candidate = -1;
        private double _visibleTime, _unseenTime, _waitTime, _travelTime;
        private bool _reachedTravelEnd;
        public SentinelState State { get; private set; } = SentinelState.Patrol;
        public SentinelState PreviousState { get; private set; } = SentinelState.Patrol;
        public bool StateChanged { get; private set; }
        public Vector3 Destination { get; private set; }
        public float DesiredSpeed => State == SentinelState.Chase ? _chaseSpeed : _patrolSpeed;
        public bool HasDestination { get; private set; } = true;
        public int TargetIndex { get; private set; } = -1;
        public int TrackedTargetIndex { get; private set; } = -1;

        /// <summary>Captura datos y puntos válidos; las modificaciones posteriores no alteran esta instancia.</summary>
        public SentinelBrain(SentinelData data, Vector3[] patrolPoints)
        {
            if (ReferenceEquals(data, null) || !data.IsValid)
                throw new ArgumentException("Datos de Centinela inválidos.", nameof(data));
            if (patrolPoints == null || patrolPoints.Length == 0)
                throw new ArgumentException("Se requiere al menos un punto de patrulla.", nameof(patrolPoints));
            _patrolPoints = (Vector3[])patrolPoints.Clone();
            _patrolSpeed = data.PatrolSpeed;
            _chaseSpeed = data.ChaseSpeed;
            _detectionDelay = data.DetectionDelay;
            _loseSightTime = data.LoseSightTime;
            _searchDuration = data.SearchDuration;
            _patrolWaitTime = data.PatrolWaitTime;
            _arrivalTolerance = data.ArrivalTolerance;
            _maxTravelTime = data.MaxTravelTime;
            Destination = _patrolPoints[0];
        }

        /// <summary>Avanza una vez por paso del conductor; no asigna memoria ni mueve objetos.</summary>
        public void Step(in SentinelPerception perception, Vector3 position, SimulationStep step,
            bool reachedNavigableEnd = false)
        {
            PreviousState = State;
            StateChanged = false;
            bool visible = perception.VisibleTarget >= 0;
            if (State != SentinelState.Chase)
            {
                if (!visible || _candidate != perception.VisibleTarget) _visibleTime = 0d;
                _candidate = visible ? perception.VisibleTarget : -1;
                if (visible)
                {
                    _visibleTime += step.DeltaTime;
                    if (perception.InProximity || Elapsed(_visibleTime, _detectionDelay * perception.DetectionMultiplier))
                    {
                        ChangeState(SentinelState.Chase);
                        TargetIndex = perception.VisibleTarget;
                        TrackedTargetIndex = TargetIndex;
                        Destination = perception.TargetPosition;
                        return;
                    }
                }
            }

            if (State == SentinelState.Chase)
            {
                if (visible)
                {
                    TargetIndex = perception.VisibleTarget;
                    TrackedTargetIndex = TargetIndex;
                    Destination = perception.TargetPosition;
                    _unseenTime = 0d;
                }
                else
                {
                    _unseenTime += step.DeltaTime;
                    if (Elapsed(_unseenTime, _loseSightTime)) ChangeState(SentinelState.Search);
                }
                return;
            }

            bool withinTolerance = HorizontalDistanceSquared(position, Destination) <= _arrivalTolerance * _arrivalTolerance;
            if (!withinTolerance && !_reachedTravelEnd) _travelTime += step.DeltaTime;
            // Una llegada al extremo alcanzable o por tiempo se conserva durante la espera.
            _reachedTravelEnd |= reachedNavigableEnd || Elapsed(_travelTime, _maxTravelTime);
            bool arrived = withinTolerance || _reachedTravelEnd;
            HasDestination = !arrived;
            if (!arrived)
            {
                _waitTime = 0d;
                return;
            }
            _waitTime += step.DeltaTime;
            if (State == SentinelState.Search)
            {
                if (!Elapsed(_waitTime, _searchDuration)) return;
                _patrolIndex = NearestPatrolPoint(position);
                ChangeState(SentinelState.Patrol);
            }
            else
            {
                if (!Elapsed(_waitTime, _patrolWaitTime)) return;
                _patrolIndex = (_patrolIndex + 1) % _patrolPoints.Length;
                _waitTime = 0d;
                ResetTravel();
                HasDestination = true;
            }
            Destination = _patrolPoints[_patrolIndex];
        }

        /// <summary>Reanuda buscando en el sitio; el controlador publica la transición desde Manipulated.</summary>
        public void ResumeAt(Vector3 position)
        {
            PreviousState = State;
            ChangeState(SentinelState.Search);
            StateChanged = PreviousState != State;
            Destination = position;
            HasDestination = false;
        }

        /// <summary>D-059: navega al aviso y solo al llegar empieza SearchDuration. Nunca corta Chase.</summary>
        public bool InvestigateAt(Vector3 position)
        {
            if (State == SentinelState.Chase) return false;
            PreviousState = State;
            ChangeState(SentinelState.Search);
            StateChanged = PreviousState != State;
            TrackedTargetIndex = -1;
            Destination = position;
            HasDestination = true;
            return true;
        }

        /// <summary>Search conserva la identidad perseguida; no altera una persecución del compañero.</summary>
        public bool ForgetTarget(int target, Vector3 position)
        {
            if (target < 0 || TrackedTargetIndex != target
                || (State != SentinelState.Chase && State != SentinelState.Search)) return false;
            PreviousState = State;
            _patrolIndex = NearestPatrolPoint(position);
            ChangeState(SentinelState.Patrol);
            _candidate = -1;
            _visibleTime = 0d;
            Destination = _patrolPoints[_patrolIndex];
            return true;
        }

        private void ChangeState(SentinelState state)
        {
            State = state;
            StateChanged = true;
            TargetIndex = -1;
            if (state == SentinelState.Patrol) TrackedTargetIndex = -1;
            HasDestination = true;
            // Search y Patrol comparten la detección continua incluso al terminar la búsqueda.
            if (state != SentinelState.Patrol)
            {
                _candidate = -1;
                _visibleTime = 0d;
            }
            _unseenTime = _waitTime = 0d;
            ResetTravel();
        }

        private void ResetTravel()
        {
            _travelTime = 0d;
            _reachedTravelEnd = false;
        }

        private int NearestPatrolPoint(Vector3 position)
        {
            int nearest = 0;
            float distance = (position - _patrolPoints[0]).sqrMagnitude;
            for (int i = 1; i < _patrolPoints.Length; ++i)
            {
                float candidate = (position - _patrolPoints[i]).sqrMagnitude;
                if (candidate >= distance) continue;
                distance = candidate;
                nearest = i;
            }
            return nearest;
        }

        private static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return x * x + z * z;
        }

        // El error de DeltaTime float se acumula: cubre también 750 pasos de 0,02 frente a 15 s.
        private static bool Elapsed(double elapsed, float duration)
            => elapsed + Math.Max(1d, duration) * 0.0000001d >= duration;
    }
}
