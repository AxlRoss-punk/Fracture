using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Physics;
using UnityEngine;
using UnityEngine.AI;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.AI
{
    [DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent), typeof(Rigidbody))]
    public sealed class SentinelController : MonoBehaviour, IManipulationHost, ISentinelAdhesionTarget, IMagneticStateSource, IStunnable, IStunStateSource, ICampaignEnemyRestore
    {
        [SerializeField] private SentinelData _data = null;
        [SerializeField, Tooltip("D-060: ojo autoritativo del jefe; vacío usa EyeHeight.")]
        private Transform _beamOrigin;
        private GuardianBeamRules _beam;
        private BeamSafeZoneRules _beamSafeZones;
        public BeamSafeZoneRules BeamSafeZones => _beamSafeZones ?? (_beamSafeZones = BeamSafeZone.Resolve(gameObject.scene));
        /// <summary>Fusion usa la escena del layout, aunque Runner cree el actor en otra escena.</summary>
        public void ConfigureBeamSafeZones(UnityEngine.SceneManagement.Scene scene)
            => _beamSafeZones = BeamSafeZone.Resolve(scene);
        private GuardianBeamPresenter _beamPresenter;
        private bool _beamMissionActive = true;
        private bool _beamNeedsRecharge;
        public GuardianBeamSnapshot Beam => _beam?.Snapshot ?? default;
        public void SetBeamMissionActive(bool active) { _beamMissionActive = active; if (!active) CancelBeam(); }
        public void ResetBeam(in SimulationStep step)
        { _beamNeedsRecharge = false; _beam?.Reset(step); PresentBeam(Beam, step.Tick, step.DeltaTime); }
        public bool TakeBeamPulse(ulong tick, out GuardianBeamSnapshot pulse)
        { pulse = default; return _beam != null && _beam.TakePulse(tick, out pulse); }
        public void PresentBeam(GuardianBeamSnapshot snapshot, ulong tick, float delta)
        {
            if (!_data || !_data.BeamSettings.Enabled) return;
            if (!_beamPresenter) _beamPresenter = GetComponent<GuardianBeamPresenter>() ?? gameObject.AddComponent<GuardianBeamPresenter>();
            _beamPresenter.Present(snapshot, tick, delta, _data.BeamSettings.Range, _data.OccluderMask);
        }
        private void StepBeam(in SimulationStep step, in SentinelPerception perception, bool interrupted)
        {
            if (_beam == null) return;
            // Una baja de objetivo recibida entre pasos inicia la recarga con el tick del conductor actual.
            if (_beamNeedsRecharge) { _beam.Reset(step); _beamNeedsRecharge = false; }
            Vector3 origin = _beamOrigin ? _beamOrigin.position : transform.position + Vector3.up * _data.EyeHeight;
            Vector3 aim = perception.TargetPosition;
            if (perception.VisibleTarget >= 0 && perception.VisibleTarget < _targets.Length && _targets[perception.VisibleTarget])
            {
                var capsule = _targets[perception.VisibleTarget].GetComponent<Collider>();
                if (capsule) aim = capsule.bounds.center;
            }
            _beam.Step(step, State, perception.VisibleTarget, origin, aim, interrupted || !_beamMissionActive,
                BeamSafeZones.Contains(aim), GuardianBeamRules.Faces(transform.position, transform.forward, aim, _data.FieldOfViewDegrees));
            PresentBeam(Beam, step.Tick, step.DeltaTime);
        }
        private void CancelBeam()
        {
            if (_beam == null || _lastDelta <= 0) return;
            _beamNeedsRecharge |= Beam.Phase == GuardianBeamPhase.Warning || Beam.Phase == GuardianBeamPhase.Firing;
            _beam.Cancel(new SimulationStep(_lastTick, _lastDelta, _lastTime));
            PresentBeam(Beam, _lastTick, _lastDelta);
        }
        [SerializeField] private Transform[] _patrolPoints = new Transform[0];
        [SerializeField] private Transform[] _targets = new Transform[0];
        [SerializeField] private ulong _entityId = 0;
        [SerializeField] private BoxCollider[] _neutralizationZones = new BoxCollider[0];
        [SerializeField, Tooltip("D-059: estabilizadores vigilados de este encuentro. Vacía excluye al actor (incluido el jefe).")]
        private MonoBehaviour[] _watchedStabilizers = Array.Empty<MonoBehaviour>();
        private SentinelAlertRules _alert;
        private SentinelAlertSource[] _alertSources;
        private MissionSnapshot _alertSnapshot;
        private ulong _alertEpoch, _alertExpectedRevision;
        private bool _alertCompleted, _alertHasSnapshot;
        public bool IsAlert => _alert != null && _alert.IsAlert;
        public MonoBehaviour[] CaptureWatchedStabilizers() => _watchedStabilizers == null
            ? Array.Empty<MonoBehaviour>() : (MonoBehaviour[])_watchedStabilizers.Clone();

        /// <summary>Catálogo Fusion: copia la asignación de escena antes de simular; no hereda la del prefab.</summary>
        public bool ConfigureAlertStabilizers(MonoBehaviour[] stabilizers)
        {
            if (_hasStep || stabilizers == null) return false;
            for (int i = 0; i < stabilizers.Length; ++i)
            {
                if (!stabilizers[i] || !(stabilizers[i] is IInteractable source) || !source.Id.IsValid) return false;
                for (int j = 0; j < i; ++j) if (source.Id == ((IInteractable)stabilizers[j]).Id) return false;
            }
            ClearAlerts();
            _watchedStabilizers = (MonoBehaviour[])stabilizers.Clone();
            return true;
        }

        private void InitializeAlert()
        {
            // D-062: un robot de emboscada conserva el perfil de alerta sin estabilizadores para su pulso.
            if (_alert != null || !_data || !_data.AlertSettings.Enabled || _watchedStabilizers == null
                || (_watchedStabilizers.Length == 0 && !_ambushSlot)) return;
            var ids = new ObjectiveId[_watchedStabilizers.Length];
            for (int i = 0; i < ids.Length; ++i)
            {
                if (!_watchedStabilizers[i] || !(_watchedStabilizers[i] is IInteractable source) || !source.Id.IsValid)
                    throw new ArgumentException("D-059 requiere estabilizadores vigilados válidos.");
                ids[i] = source.Id;
            }
            _alert = new SentinelAlertRules(_data.AlertSettings, ids);
            _alertSources = new SentinelAlertSource[ids.Length];
        }

        /// <summary>Los adaptadores autoritativos limpian al soltar la misión; no conserva listeners ni objetos de Missions.</summary>
        public void ClearAlerts()
        {
            _alert?.Clear(); _alert = null; _alertSources = null; _alertHasSnapshot = false;
            _alertSnapshot = default;
        }

        /// <summary>Solo Offline/host reenvía ObjectiveStateChanged antes de su snapshot, con el paso del conductor.</summary>
        public void ObserveAlertObjective(ObjectiveStateChanged change, in SimulationStep step)
        {
            InitializeAlert();
            if (_alert == null || !_alertHasSnapshot) return;
            // MissionObjectives publica esta revisión antes del snapshot correspondiente, también al cancelar E.
            _alertExpectedRevision = change.Revision;
            if (!isActiveAndEnabled || _brain == null || _neutralized) return;
            foreach (var stabilizer in _watchedStabilizers)
            {
                if (!stabilizer || ((IInteractable)stabilizer).Id != change.Current.Id) continue;
                SynchronizeNavigationPose();
                if (!_alert.TryPulse(change, transform.position, stabilizer.transform.position, step)) return;
                // El pulso conserva sus efectos durante interrupciones, pero no las cancela ni difiere la convocatoria.
                if (_encounterInactive || _adhered || _manipulated || _hasImpact || InFallZone()
                    || (_stun != null && _stun.Snapshot.IsStunned(step.Tick))) return;
                SentinelState previous = State;
                if (!_brain.InvestigateAt(stabilizer.transform.position)) return;
                _stunFromNavigation = false; // Si venció en este tick, ResumeAt no debe borrar el nuevo destino.
                _destinationApplied = false;
                // El conductor aplicará navegación y percepción en el siguiente Simulate, con su tiempo real.
                if (previous != State) StateChanged?.Invoke(new SentinelStateChanged(Id, previous, State, step.Tick));
                return;
            }
        }

        /// <summary>Foto actual sin reproducir activaciones. Una restauración o época nueva limpia pulsos.</summary>
        public void ObserveAlertSnapshot(MissionSnapshot snapshot)
        {
            InitializeAlert();
            if (_alert == null) return;
            // Restore no emite ObjectiveStateChanged; R crea otra época. Ambas fotos limpian pulsos sin reproducir E.
            bool completion = snapshot.IsCompleted && !_alertCompleted && snapshot.Revision == _alertExpectedRevision + 1;
            if (_alertHasSnapshot && (snapshot.Epoch != _alertEpoch
                || (snapshot.Revision != _alertExpectedRevision && !completion))) _alert.Clear();
            _alertEpoch = snapshot.Epoch; _alertExpectedRevision = snapshot.Revision;
            _alertCompleted = snapshot.IsCompleted;
            _alertSnapshot = snapshot; _alertHasSnapshot = true;
        }

        private void SampleAlert(in SimulationStep step)
        {
            if (_alert == null || !_alertHasSnapshot) return;
            MissionSnapshot snapshot = _alertSnapshot;
            for (int i = 0; i < _watchedStabilizers.Length; ++i)
            {
                var stabilizer = _watchedStabilizers[i];
                bool pending = false;
                if (stabilizer) for (int j = 0; j < snapshot.Count; ++j)
                    if (snapshot[j].Id == ((IInteractable)stabilizer).Id) { pending = !snapshot[j].IsActivated; break; }
                _alertSources[i] = stabilizer
                    ? new SentinelAlertSource(((IInteractable)stabilizer).Id, stabilizer.transform.position, pending) : default;
            }
            _alert.Step(transform.position, _alertSources, step);
        }
        private NavMeshAgent _agent;
        private Rigidbody _body;
        private ManipulableBody _manipulable;
        private Collider[] _colliders;
        private readonly RaycastHit[] _supportHits = new RaycastHit[16];
        private Vector3 _initialPosition, _velocityBeforeContact;
        private Quaternion _initialRotation;
        private Quaternion _navigationRotation;
        private bool _manipulated, _neutralized, _hasStep, _hasImpact;
        private bool _encounterInactive;
        private GuardianEncounterRules _guardianEncounter;
        private SentinelStunRules _stun;
        private ulong _stunRun, _stunEpoch;
        private bool _stunFromNavigation;
        public EntityId StunId => Id;
        public ulong StunGeneration => _stunEpoch;
        public SentinelStunSnapshot Stun => _stun?.Snapshot ?? default;
        public event Action<SentinelStunSnapshot> StunChanged;
        public bool IsStunned { get; private set; }
        public event Action<bool> StunStateChanged;
        private void PresentStunState(bool active)
        { if (IsStunned != active) { IsStunned = active; StunStateChanged?.Invoke(active); } }
        /// <summary>Solo B1 autoritativo habilita este control; Legacy nunca configura el ámbito.</summary>
        public void ConfigureCampaignStun(ulong run, ulong epoch)
        {
            if (!_data || !_data.HasValidStunProfile || run == 0 || epoch == 0) throw new ArgumentException("Aturdimiento sin perfil o ámbito.");
            if (_stunRun == run && _stunEpoch == epoch) return;
            _stunRun = run; _stunEpoch = epoch;
            _stun = new SentinelStunRules(_data.StunSeconds, _data.StunImmunitySeconds);
            _stunFromNavigation = false; PresentStunState(false); StunChanged?.Invoke(Stun);
            if (_data.Kind == SentinelKind.Guardian && _data.ActivationPolicy == SentinelActivationPolicy.AtStart)
            { _guardianEncounter = null; SetEncounterActive(true); }
        }
        public bool TryStun(in CampaignActionContext context, in SimulationStep step, float duration)
        {
            // duration no otorga poder al solicitante: siempre manda la resistencia copiada del actor.
            if (!isActiveAndEnabled || _stun == null || _neutralized || _hasImpact || InFallZone()
                || !context.Matches(_stunRun, _stunEpoch, context.Command.Player, context.Command.Generation, Id, StunGeneration)
                || !_stun.TryStun(step, _neutralized)) return false;
            SynchronizeNavigationPose();
            _stunFromNavigation = !_manipulated && !_adhered;
            if (_stunFromNavigation && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = true;
            _destinationApplied = false; PresentStunState(true); StunChanged?.Invoke(Stun); return true;
        }
        /// <summary>Solo presentación del proxy. No cambia navegación ni pose.</summary>
        public void PresentStun(SentinelStunSnapshot snapshot, ulong tick)
        { PresentStunState(snapshot.IsStunned(tick)); StunChanged?.Invoke(snapshot); }
        public bool EncounterActive => !_encounterInactive;
        /// <summary>N3: conserva colisión y neutralización ambiental; nunca resucita al activar S2.</summary>
        public void SetEncounterActive(bool active)
        {
            if (_neutralized || _encounterInactive == !active) return;
            _encounterInactive = !active;
            if (!active) _ambushGraceUntilTick = 0;
            if (_agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = !active;
            _destinationApplied = false;
        }
        // D-062: ranura de emboscada y gracia de captura tras despertar (solo la fija WakeForAmbush).
        private bool _ambushSlot;
        private ulong _ambushGraceUntilTick;
        public bool IsAmbushSlot => _ambushSlot;
        public bool AmbushCatchGraceActive => AmbushRules.BlocksCatch(_lastTick, _ambushGraceUntilTick);
        /// <summary>D-062: Offline/host marca el actor antes de simular; permite el perfil de alerta sin estabilizadores.</summary>
        public void ConfigureAmbushSlot() => _ambushSlot = true;
        /// <summary>
        /// D-062: solo Offline/host, en la transición autoritativa de su parte. Nunca resucita a un neutralizado.
        /// Despierta, concede la gracia de captura, emite el pulso de alerta D-059 y busca en el origen.
        /// </summary>
        public bool WakeForAmbush(Vector3 origin, in SimulationStep step)
        {
            if (!isActiveAndEnabled || _brain == null || _neutralized || step.DeltaTime <= 0f) return false;
            _ambushSlot = true;
            SetEncounterActive(true);
            _ambushGraceUntilTick = AmbushRules.GraceUntilTick(step.Tick, step.DeltaTime, AmbushRules.CatchGraceSeconds);
            InitializeAlert();
            if (_alert != null && _alertHasSnapshot) _alert.TryPulseAt(step);
            SynchronizeNavigationPose();
            // Como el pulso D-059: conserva sus efectos durante interrupciones, pero no las cancela.
            if (_adhered || _manipulated || _hasImpact || InFallZone()
                || (_stun != null && _stun.Snapshot.IsStunned(step.Tick))) return true;
            SentinelState previous = State;
            if (!_brain.InvestigateAt(origin)) return true;
            _stunFromNavigation = false;
            _destinationApplied = false;
            if (previous != State) StateChanged?.Invoke(new SentinelStateChanged(Id, previous, State, step.Tick));
            return true;
        }
        /// <summary>D-048: el primer N2-R1 válido libera al Guardián; retirar la pieza no reinicia el encuentro.</summary>
        public void AdvanceGuardianEncounter(bool receptorActive)
        {
            if (_guardianEncounter == null) return;
            bool wasReleased = _guardianEncounter.IsReleased;
            _guardianEncounter.Advance(receptorActive);
            // Solo al liberar: SetEncounterActive anula el destino aplicado y forzaría un repath por tick.
            if (_guardianEncounter.IsReleased != wasReleased) SetEncounterActive(true);
        }
        private bool _adhered, _hasAdhesionRelease, _adhesionFromNavigation;
        private ulong _adhesionReleaseTick;
        private Vector3 _adhesionPosition;
        private Quaternion _adhesionRotation;
        public bool IsAdhered => _adhered;
        public Rigidbody AdhesionBody => _body ? _body : GetComponent<Rigidbody>();
        public bool IsAdhesionAvailable => isActiveAndEnabled && _brain != null && !_neutralized && _body;
        public float AdhesionSeconds => _data.AdhesionSeconds;
        public float AdhesionImmunitySeconds => _data.AdhesionImmunitySeconds;
        public int NeutralizedBodyLayer => _data.NeutralizedBodyLayer;
        public MagneticPolarity Polarity { get; private set; }
        public ulong AdhesionExpiresTick { get; private set; }
        public bool IsAttached => Polarity != MagneticPolarity.None;
        private event Action<MagneticPolarity, bool> MagneticStateChanged;
        event Action<MagneticPolarity, bool> IMagneticStateSource.StateChanged
        { add => MagneticStateChanged += value; remove => MagneticStateChanged -= value; }
        public event Action<AdhesionRelease> AdhesionInterrupted;
        private ulong _lastTick;
        private double _lastTime, _settledTime, _strandedTime, _impactMomentum;
        private float _lastDelta;
        private EntityId _impactor;
        private SentinelBrain _brain;
        private Vector3 _lastDestination;
        private double _lastRepathTime;
        private bool _destinationApplied;
        private readonly HashSet<Transform> _unavailableTargets = new HashSet<Transform>();
        private readonly Dictionary<Transform, CamouflageEffect> _camouflage = new Dictionary<Transform, CamouflageEffect>();
        public SentinelState State => _neutralized ? SentinelState.Neutralized
            : _manipulated || _adhered ? SentinelState.Manipulated : _brain != null ? _brain.State : SentinelState.Patrol;
        public EntityId Id => new EntityId(_entityId);
        public SentinelData Data => _data;
        public Transform[] CapturePatrolPoints() => _patrolPoints == null ? null : (Transform[])_patrolPoints.Clone();
        public BoxCollider[] CaptureNeutralizationZones() => _neutralizationZones == null ? null : (BoxCollider[])_neutralizationZones.Clone();
        public int TargetIndex => !_manipulated && !_adhered && !_neutralized && _brain != null ? _brain.TargetIndex : -1;
        public event Action<SentinelStateChanged> StateChanged;
        public event Action<SentinelNeutralized> Neutralized;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _body = GetComponent<Rigidbody>();
            _manipulable = GetComponent<ManipulableBody>();
            _colliders = GetComponentsInChildren<Collider>(true);
            _initialPosition = _body.position;
            _initialRotation = _body.rotation;
            _body.isKinematic = true;
            _body.constraints = RigidbodyConstraints.None;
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
            ApplyProfile();
            if (_encounterInactive && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = true;
        }

        /// <summary>Cede la pose antes de la habilidad; notifica con el último tick conocido (0 antes del primero).</summary>
        public bool PrepareForManipulation(ManipulationCapabilities kind)
        {
            if (!isActiveAndEnabled || _brain == null || _neutralized) return false;
            SentinelState previous = State;
            // La adhesión usa cuerpo cinemático: la habilidad debe pasar por este relevo antes de escribir velocidad.
            bool wasAdhered = _adhered;
            if (wasAdhered) RestoreAdhesionPose();
            _adhered = false;
            if (wasAdhered)
            {
                PresentAdhesion(MagneticPolarity.None, 0);
                AdhesionInterrupted?.Invoke(kind == ManipulationCapabilities.Gravity ? AdhesionRelease.Gravity : AdhesionRelease.Push);
            }
            if (_manipulated) return !_body.isKinematic;
            SynchronizeNavigationPose();
            _agent.enabled = false;
            _body.isKinematic = false;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.constraints = RigidbodyConstraints.FreezeRotation;
            _body.WakeUp();
            _manipulated = true;
            _destinationApplied = false;
            _settledTime = _strandedTime = 0d;
            StateChanged?.Invoke(new SentinelStateChanged(Id, previous, State, _lastTick));
            return true;
        }

        /// <summary>Único escritor autoritativo. Inmóvil no entra en SimulateManipulated ni puede asentarse antes de plazo.</summary>
        public void ApplyAdhesion(MagneticPolarity sign, ulong expiresTick, in SimulationStep step)
        {
            if (sign != MagneticPolarity.None)
            {
                if (!_adhered)
                {
                    SynchronizeNavigationPose();
                    SentinelState previous = State;
                    // Pose fijada sobre el NavMesh: al vencer puede reanudar sin pasar por la recuperación física.
                    _adhesionFromNavigation = !_manipulated && _agent.enabled && _agent.isOnNavMesh;
                    _agent.enabled = false;
                    if (!_body.isKinematic) _body.linearVelocity = _body.angularVelocity = Vector3.zero;
                    _manipulable?.RestoreGravity(); // El cuerpo cinemático también cancela este efecto en el mundo físico.
                    _body.isKinematic = true;
                    _adhesionPosition = _body.position; _adhesionRotation = _body.rotation;
                    _manipulated = false;
                    _adhered = true;
                    _destinationApplied = false;
                    _velocityBeforeContact = Vector3.zero;
                    StateChanged?.Invoke(new SentinelStateChanged(Id, previous, State, step.Tick));
                }
                RestoreAdhesionPose();
                PresentAdhesion(sign, expiresTick);
                return;
            }
            PresentAdhesion(sign, 0);
            if (!_adhered) return;
            RestoreAdhesionPose();
            _adhered = false;
            _manipulated = true;
            _body.isKinematic = false;
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            _body.constraints = RigidbodyConstraints.FreezeRotation;
            _body.WakeUp();
            _settledTime = _strandedTime = 0d;
            // D-045: si se adhirió navegando, la pose no cambió y reanuda Search en el sitio en este tick
            // (HasSupport solo mira 5 cm bajo el collider y la pose de navegación queda ~8 cm sobre el suelo).
            // Si se adhirió bajo física, exige soporte; sin soporte/NavMesh, vuelve a recuperación física.
            bool fromNavigation = _adhesionFromNavigation; _adhesionFromNavigation = false;
            if ((fromNavigation || HasSupport()) && NavMesh.SamplePosition(_body.position, out var hit, _data.NavMeshSnapDistance, NavMesh.AllAreas))
                ResumeNavigation(hit.position, _body.rotation, step);
            _hasAdhesionRelease = true; _adhesionReleaseTick = step.Tick;
        }

        private void RestoreAdhesionPose()
        {
            _body.position = _adhesionPosition; _body.rotation = _adhesionRotation;
            transform.SetPositionAndRotation(_adhesionPosition, _adhesionRotation);
        }

        /// <summary>Proxies solo actualizan eventos visuales; nunca habilitan agentes ni física.</summary>
        public void PresentAdhesion(MagneticPolarity sign, ulong expiresTick)
        {
            if (Polarity == sign && AdhesionExpiresTick == expiresTick) return;
            Polarity = sign; AdhesionExpiresTick = expiresTick;
            MagneticStateChanged?.Invoke(sign, sign != MagneticPolarity.None);
        }

        /// <summary>Solo el conductor consume evidencia y alterna el escritor de pose.</summary>
        public void Simulate(SimulationStep step)
        {
            if (!isActiveAndEnabled || _brain == null || _neutralized || step.DeltaTime <= 0f
                || (_hasStep && (step.Tick <= _lastTick || step.Time < _lastTime))) return;
            SynchronizeNavigationPose(step.DeltaTime);
            if (_adhered) RestoreAdhesionPose(); // Render puede interpolar Transform en el host; no altera la pose simulada.
            _hasStep = true;
            _lastTick = step.Tick;
            _lastTime = step.Time;
            _lastDelta = step.DeltaTime;
            SampleAlert(step);
            if (_stun != null) PresentStunState(_stun.Snapshot.IsStunned(step.Tick));
            if (InFallZone())
            {
                Neutralize(NeutralizationCause.Fall, default, step.Tick);
                return;
            }
            if (_hasImpact)
            {
                Neutralize(NeutralizationCause.Impact, _impactor, step.Tick);
                return;
            }
            // Velocidad propia antes del próximo contacto; cinemático cuenta como quieto para PhysX.
            _velocityBeforeContact = _body.isKinematic ? Vector3.zero : _body.linearVelocity;
            bool stunned = _stun != null && _stun.Snapshot.IsStunned(step.Tick);
            bool beamInterrupted = _encounterInactive || stunned || _adhered || _manipulated;
            if (beamInterrupted) StepBeam(step, new SentinelPerception(-1, default, false), true);
            if (_encounterInactive) return;
            if (!stunned && _stunFromNavigation)
            {
                _stunFromNavigation = false;
                if (!_manipulated && !_adhered)
                {
                    var previous = State; _brain.ResumeAt(_body.position); _destinationApplied = false;
                    ApplyNavigation(step); StateChanged?.Invoke(new SentinelStateChanged(Id, previous, State, step.Tick));
                    return;
                }
            }
            if (_adhered || (_hasAdhesionRelease && _adhesionReleaseTick == step.Tick)) return;
            if (_manipulated)
            {
                SimulateManipulated(step);
                return;
            }
            if (stunned) { ApplyNavigation(step); return; }
            // B7: el camuflaje no anula una persecución ya establecida sobre ese objetivo.
            Transform exempt = _brain.State == SentinelState.Chase && _brain.TrackedTargetIndex >= 0
                && _brain.TrackedTargetIndex < _targets.Length ? _targets[_brain.TrackedTargetIndex] : null;
            SentinelPerception perception = SentinelSensor.Sense(transform.position, transform.forward, _targets, _data,
                _unavailableTargets, _camouflage.Count == 0 ? null : _camouflage, exempt, _alert?.RangeMultiplier ?? 1f);
            bool reachedNavigableEnd = _agent.isActiveAndEnabled && _agent.isOnNavMesh
                && !_agent.pathPending && _destinationApplied
                && (_agent.pathStatus != NavMeshPathStatus.PathComplete || !_agent.hasPath)
                && _agent.remainingDistance <= _agent.stoppingDistance + 0.05f;
            _brain.Step(perception, transform.position, step, reachedNavigableEnd);
            StepBeam(step, perception, false);
            ApplyNavigation(step);
            if (_brain.StateChanged)
                StateChanged?.Invoke(new SentinelStateChanged(Id, _brain.PreviousState, _brain.State, step.Tick));
        }

        private bool InFallZone()
        {
            if (_neutralizationZones == null) return false;
            foreach (BoxCollider zone in _neutralizationZones)
                if (zone && zone.bounds.Contains(_body.worldCenterOfMass)) return true;
            return false;
        }

        private void OnCollisionEnter(Collision collision) => RecordImpact(collision);
        private void OnCollisionStay(Collision collision) => RecordImpact(collision);

        // Los callbacks no cambian estados ni aplican fuerzas; el siguiente paso consume el mayor momento.
        private void RecordImpact(Collision collision)
        {
            if (!isActiveAndEnabled || _brain == null || _neutralized || collision.contactCount == 0) return;
            Rigidbody other = collision.rigidbody;
            if (!other || other == _body || other.isKinematic) return;
            ManipulableBody manipulable = other.GetComponent<ManipulableBody>();
            if (!manipulable || !manipulable.isActiveAndEnabled) return;
            // Solo cuenta lo que aporta el cuerpo que golpea: chocar el Centinela contra una caja quieta no neutraliza.
            float speed = SentinelImpactRules.ImpactorNormalSpeed(collision.relativeVelocity,
                collision.GetContact(0).normal, _body.worldCenterOfMass - other.worldCenterOfMass,
                _velocityBeforeContact);
            if (!SentinelImpactRules.IsNeutralizingImpact(other.mass, speed, _data)) return;
            double momentum = (double)other.mass * speed;
            if (_hasImpact && momentum <= _impactMomentum) return;
            _hasImpact = true;
            _impactMomentum = momentum;
            _impactor = manipulable.Id;
        }

        private void Neutralize(NeutralizationCause cause, EntityId impactor, ulong tick)
        {
            SentinelState previous = State;
            _neutralized = true;
            CancelBeam();
            _alert?.Clear();
            _stun?.Clear(); _stunFromNavigation = false; PresentStunState(false); StunChanged?.Invoke(Stun);
            _adhered = false;
            PresentAdhesion(MagneticPolarity.None, 0);
            AdhesionInterrupted?.Invoke(AdhesionRelease.Neutralized);
            _manipulated = false;
            _hasImpact = false;
            _impactMomentum = 0d;
            _impactor = default;
            _agent.enabled = false;
            _body.isKinematic = false;
            _body.constraints = RigidbodyConstraints.None;
            _body.WakeUp();
            // D-025: la matriz de capas conserva colisiones con cajas y entorno, excluye al jugador.
            foreach (Collider collider in _colliders)
                if (collider) collider.gameObject.layer = _data.NeutralizedBodyLayer;
            StateChanged?.Invoke(new SentinelStateChanged(Id, previous, State, tick));
            Neutralized?.Invoke(new SentinelNeutralized(Id, cause, tick, impactor));
        }

        public EntityId PersistentEnemyId => Id;
        public bool IsPersistentlyNeutralized => _neutralized;
        public bool CanRestoreEnemy => _brain != null && _body && _agent && _data && isActiveAndEnabled;
        /// <summary>B4: sobre el actor canónico recién creado, sin eventos de neutralización/recompensa.</summary>
        public void RestoreNeutralizedSilently()
        {
            if (!CanRestoreEnemy) throw new System.InvalidOperationException("Actor canónico no preparado.");
            _neutralized = true; _stun?.Clear(); _stunFromNavigation = false; PresentStunState(false);
            CancelBeam();
            _alert?.Clear();
            _adhered = _manipulated = _hasImpact = false; _impactMomentum = 0; _impactor = default;
            _agent.enabled = false; _body.isKinematic = false; _body.useGravity = true;
            _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero;
            _body.position = _initialPosition; _body.rotation = _initialRotation;
            transform.SetPositionAndRotation(_initialPosition, _initialRotation);
            _body.constraints = RigidbodyConstraints.None;
            foreach (Collider collider in _colliders) if (collider) collider.gameObject.layer = _data.NeutralizedBodyLayer;
            PresentAdhesion(MagneticPolarity.None, 0);
        }

        /// <summary>
        /// Sustituye la lista de objetivos en tiempo de ejecución (F3-06: los jugadores de red entran y salen).
        /// Rechaza listas nulas o con elementos nulos y conserva la anterior; limpia los marcados no disponibles.
        /// </summary>
        public bool SetTargets(Transform[] targets)
        {
            if (!ValidTargets(targets)) return false;
            // Un índice reutilizado tras desconectar/entrar otro jugador no conserva el objetivo de una descarga.
            CancelBeam();
            _targets = (Transform[])targets.Clone();
            _unavailableTargets.RemoveWhere(target => !target || System.Array.IndexOf(_targets, target) < 0);
            foreach (var stale in new List<Transform>(_camouflage.Keys))
                if (!stale || System.Array.IndexOf(_targets, stale) < 0) _camouflage.Remove(stale);
            return true;
        }

        /// <summary>F3-08b: sustituye el diseño del prefab por el de la escena antes del primer paso del host.</summary>
        public bool ConfigureWorld(Transform[] patrolPoints, BoxCollider[] neutralizationZones, in Pose initialPose,
            SentinelData data = null, EntityId id = default)
        {
            SentinelData selectedData = data ? data : _data;
            if (_hasStep || !selectedData || !selectedData.IsValid || !ValidPoints(patrolPoints) || neutralizationZones == null) return false;
            foreach (BoxCollider zone in neutralizationZones) if (!zone) return false;
            _data = selectedData;
            if (id.IsValid) _entityId = id.Value;
            _patrolPoints = (Transform[])patrolPoints.Clone();
            _neutralizationZones = (BoxCollider[])neutralizationZones.Clone();
            var points = new Vector3[_patrolPoints.Length];
            for (int i = 0; i < points.Length; ++i) points[i] = _patrolPoints[i].position;
            _brain = new SentinelBrain(_data, points);
            ClearAlerts();
            ApplyProfile();
            _initialPosition = initialPose.position;
            _initialRotation = initialPose.rotation;
            _destinationApplied = false;
            return true;
        }

        private void ApplyProfile()
        {
            _beam = _data.BeamSettings.Enabled ? new GuardianBeamRules(_data.BeamSettings) : null;
            if (_data.BodyMassOverride > 0f) GetComponent<Rigidbody>().mass = _data.BodyMassOverride;
            _guardianEncounter = _data.Kind == SentinelKind.Guardian ? new GuardianEncounterRules() : null;
            if (_guardianEncounter != null) SetEncounterActive(false);
        }

        /// <summary>
        /// El host llama tras aplicar la pose de aparición y antes de simular. Instanciar un prefab activo
        /// puede registrar el agente en otra posición: mover solo Transform no recoloca su simulación.
        /// ConfigureWorld sigue siendo solo configuración, también para clientes que entran tarde.
        /// </summary>
        public bool InitializeNavigation(in Pose initialPose, bool externalPosePresentation = false)
        {
            if (!isActiveAndEnabled || _brain == null || _hasStep || _manipulated || _adhered || _neutralized) return false;
            _agent.enabled = false;
            // En red Render interpola Transform también en el host cinemático. El agente debe conservar
            // su posición simulada independiente; el conductor la copia antes de percepción/captura.
            _agent.updatePosition = !externalPosePresentation;
            // NavMesh no expone una nextRotation independiente de Transform. Con presentación
            // externa, el conductor conserva el giro y usa la velocidad/angularSpeed del agente.
            _agent.updateRotation = !externalPosePresentation;
            _navigationRotation = initialPose.rotation;
            _body.position = initialPose.position;
            _body.rotation = initialPose.rotation;
            transform.SetPositionAndRotation(initialPose.position, initialPose.rotation);
            _agent.enabled = true;
            if (!_agent.Warp(initialPose.position))
            {
                _agent.enabled = false;
                return false;
            }
            // Warp puede ajustar la altura al NavMesh; PhysX debe comenzar en esa misma pose.
            _body.position = _agent.nextPosition;
            _body.rotation = initialPose.rotation;
            transform.SetPositionAndRotation(_agent.nextPosition, initialPose.rotation);
            _initialPosition = initialPose.position;
            _initialRotation = initialPose.rotation;
            if (_encounterInactive) _agent.isStopped = true;
            _destinationApplied = false;
            return true;
        }

        private void SynchronizeNavigationPose(float deltaTime = 0f)
        {
            if (_manipulated || _adhered || _neutralized || !_body.isKinematic || _agent.updatePosition
                || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return;
            Vector3 position = _agent.nextPosition;
            _navigationRotation = SentinelNavigationRotation.Advance(_navigationRotation,
                _agent.desiredVelocity, _agent.angularSpeed, _beam != null && _beam.BlocksNavigation ? 0f : deltaTime);
            Quaternion rotation = _navigationRotation;
            _body.position = position;
            _body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>B7: efecto por objetivo que la autoridad publica cada paso; nunca modifica SentinelData.</summary>
        public void SetTargetCamouflage(Transform target, CamouflageEffect effect)
        {
            if (!target) return;
            if (effect.IsNone) _camouflage.Remove(target);
            else _camouflage[target] = effect;
        }

        public void SetTargetAvailable(Transform target, bool available)
        {
            if (!target) return;
            if (!available && _brain != null && Array.IndexOf(_targets, target) == _brain.TrackedTargetIndex) CancelBeam();
            if (available) _unavailableTargets.Remove(target);
            else _unavailableTargets.Add(target);
        }

        /// <summary>Consulta después de Simulate: una neutralización del mismo tick ya excluye el alcance.</summary>
        public bool CanCatchTarget(Transform target, Vector3 playerCenter)
        {
            if (_data && !_data.CanCatch) return false; // D-063: microrrobot de emboscada, solo rayo.
            if (_beam != null && _beam.BlocksCapture) return false;
            if (_stun != null && _stun.BlocksCapture(_lastTick, _neutralized)) return false;
            if (AmbushRules.BlocksCatch(_lastTick, _ambushGraceUntilTick)) return false;
            if (_encounterInactive || !enabled || !gameObject.activeInHierarchy || _brain == null || !target || !target.gameObject.activeInHierarchy)
                return false;
            int index = Array.IndexOf(_targets, target);
            Vector3 center = _body.worldCenterOfMass;
            if (!SentinelCatchRules.CanCatch(State, TargetIndex, index, !_unavailableTargets.Contains(target),
                center, playerCenter, _data.CatchDistance, _data.CatchHeight, true)) return false;
            return SentinelSensor.Clear(transform.position + Vector3.up * _data.EyeHeight, playerCenter, _data.OccluderMask);
        }

        public void ForgetTarget(Transform target, in SimulationStep step)
        {
            if (target && _brain != null && Array.IndexOf(_targets, target) == _brain.TrackedTargetIndex) CancelBeam();
            if (_brain == null || _neutralized || _manipulated || _adhered || !target) return;
            if (!_brain.ForgetTarget(Array.IndexOf(_targets, target), transform.position)) return;
            _destinationApplied = false;
            ApplyNavigation(step);
            StateChanged?.Invoke(new SentinelStateChanged(Id, _brain.PreviousState, State, step.Tick));
        }

        private void SimulateManipulated(SimulationStep step)
        {
            if ((_manipulable && _manipulable.HasGravityEffect)
                || _body.linearVelocity.magnitude >= _data.SettleSpeed || !HasSupport())
            {
                _settledTime = _strandedTime = 0d;
                return;
            }
            _settledTime += step.DeltaTime;
            if (_settledTime + 0.000001d < _data.SettleTime) return;
            if (NavMesh.SamplePosition(_body.position, out NavMeshHit hit, _data.NavMeshSnapDistance, NavMesh.AllAreas))
            {
                _strandedTime = 0d;
                ResumeNavigation(hit.position, _body.rotation, step);
                return;
            }
            _strandedTime += step.DeltaTime;
            if (_strandedTime + 0.000001d < _data.StrandedTime) return;
            // Si el NavMesh inicial desapareció, conserva física y reintenta; nunca fabrica una neutralización.
            if (NavMesh.SamplePosition(_initialPosition, out hit, _data.NavMeshSnapDistance, NavMesh.AllAreas))
                ResumeNavigation(hit.position, _initialRotation, step);
        }

        private bool HasSupport()
        {
            // Consulta también cuerpos dormidos, cuyos callbacks Stay pueden dejar de llegar.
            Vector3 center = _body.worldCenterOfMass;
            float bottom = center.y;
            foreach (Collider collider in _colliders)
                if (collider && collider.enabled && collider.gameObject.activeInHierarchy
                    && !collider.isTrigger && collider.attachedRigidbody == _body)
                    bottom = Mathf.Min(bottom, collider.bounds.min.y);
            int count = UnityEngine.Physics.RaycastNonAlloc(center, Vector3.down, _supportHits,
                center.y - bottom + 0.05f, UnityEngine.Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
                if (_supportHits[i].collider.attachedRigidbody != _body && _supportHits[i].normal.y > 0.5f)
                    return true;
            return false;
        }

        private void ResumeNavigation(Vector3 position, Quaternion rotation, SimulationStep step)
        {
            Vector3 previousPosition = _body.position;
            Quaternion previousRotation = _body.rotation;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = true;
            _body.constraints = RigidbodyConstraints.None;
            // Reubica antes de habilitar: la recuperación puede partir lejos de cualquier NavMesh.
            _body.position = position;
            _body.rotation = rotation;
            transform.SetPositionAndRotation(position, rotation);
            _agent.enabled = true;
            if (!_agent.Warp(position))
            {
                _agent.enabled = false;
                _body.isKinematic = false;
                _body.position = previousPosition;
                _body.rotation = previousRotation;
                transform.SetPositionAndRotation(previousPosition, previousRotation);
                _body.constraints = RigidbodyConstraints.FreezeRotation;
                _body.WakeUp();
                return;
            }
            _navigationRotation = rotation;
            _manipulated = false;
            _settledTime = _strandedTime = 0d;
            _destinationApplied = false;
            // ResumeAt no se combina con Step en este tick: solo se publica Manipulated -> Search.
            _brain.ResumeAt(position);
            ApplyNavigation(step);
            StateChanged?.Invoke(new SentinelStateChanged(Id, SentinelState.Manipulated, State, step.Tick));
        }

        private void ApplyNavigation(SimulationStep step)
        {
            // La ausencia temporal de NavMesh no debe generar errores de SetDestination cada tick.
            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                _destinationApplied = false;
                return;
            }
            if (_encounterInactive || (_beam != null && _beam.BlocksNavigation)
                || (_stun != null && _stun.BlocksNavigation(step.Tick, _manipulated, _adhered, _neutralized)))
            {
                _agent.isStopped = true;
                // D-060: el jefe queda inmóvil en aviso y descarga; isStopped solo desacelera (deslizaba ~0,3 m).
                if (_beam != null && _beam.BlocksNavigation) _agent.velocity = Vector3.zero;
                _destinationApplied = false;
                return;
            }
            _agent.speed =_brain.DesiredSpeed * (State == SentinelState.Chase ? (_alert?.ChaseMultiplier ?? 1f) : 1f);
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
            CancelBeam();
            ClearAlerts();
            if (_adhered)
            {
                _adhered = false; _manipulated = true;
                PresentAdhesion(MagneticPolarity.None, 0);
                AdhesionInterrupted?.Invoke(AdhesionRelease.Unavailable);
                if (_body) { _body.isKinematic = false; _body.constraints = RigidbodyConstraints.FreezeRotation; }
            }
            if (_manipulated || _neutralized) return;
            if (_agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh) _agent.isStopped = true;
            _destinationApplied = false;
        }
    }
}
