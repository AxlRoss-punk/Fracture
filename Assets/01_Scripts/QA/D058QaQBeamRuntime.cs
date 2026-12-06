using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Networking.FusionAdapter;
using UnityEngine;

namespace Fracture.QA
{
    // Preparación sintética D-060. Nunca modifica IA, salud, escudo, balance ni geometría.
    public sealed partial class D058QaClosureRuntime
    {
        private string _beamAction, _beamObserved;
        private bool _beamHeld, _beamPositioning, _beamSafe, _beamSightRequired = true;
        private float _beamRetreatAt;
        private ulong _beamPulseBase;
        private double _beamLimit, _beamSafeUntil, _beamRetryAt, _beamFrontRetryAt, _beamUnfacedSince = -1;
        private string _beamWaitReason;

        private SentinelController BeamBoss() => (_driver ? _driver.CaptureSentinels() : NetSentinel.All.ToArray())
            .SingleOrDefault(c => c && c.Id.Value == 1002 && (!_runner || c.GetComponent<NetSentinel>().Runner == _runner));
        private NetPlayer BeamActor() => NetPlayer.All.SingleOrDefault(p => p && p.Object && p.Object.IsValid && p.Runner == _runner
            && p.HasInputAuthority == (_operator == Role));
        private Transform BeamTransform() => _driver ? Field<PlayerInputReader>(_driver, "_input").transform : BeamActor()?.transform;
        private static Vector3 BeamEye(SentinelController boss)
        {
            var eye = Field<Transform>(boss, "_beamOrigin");
            return eye ? eye.position : boss.transform.position + Vector3.up * boss.Data.EyeHeight;
        }
        // Pose SIMULADA del jefe. En Fusion, Render interpola el Transform también en el host
        // (ver SentinelController.Simulate); el agente conserva la pose que SynchronizeNavigationPose
        // copia al inicio de cada paso. QBeam-06 Client: Transform -5,399→-5,410 mientras el origen
        // simulado del aviso ya era -5,410 desde el primer tick: retraso de presentación, no movimiento.
        private Vector3 BeamBossPosition(SentinelController boss)
        {
            if (!_driver && _runner && _runner.IsServer)
            {
                var agent = boss.GetComponent<UnityEngine.AI.NavMeshAgent>();
                if (agent && agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.updatePosition) return agent.nextPosition;
            }
            return boss.transform.position;
        }
        private GuardianBeamSnapshot BeamState(SentinelController boss)
        {
            if (_driver) return boss.Beam;
            var n = boss.GetComponent<NetSentinel>();
            return new GuardianBeamSnapshot(n.BeamPhase, n.BeamStartTick, n.BeamEndTick, n.BeamDischargeId,
                n.BeamPulseId, n.BeamPulseTick, n.BeamOrigin, n.BeamDirection);
        }
        private void CaptureBeam(D058QaClosureSample s)
        {
            var boss = BeamBoss(); if (!boss) throw new InvalidOperationException("QBeam: falta jefe 1002");
            var actor = BeamTransform(); if (!actor) return; // El host puede estar preparado antes de entrar el segundo avatar.
            var capsule = actor.GetComponent<CharacterController>();
            var center = capsule ? capsule.bounds.center : actor.position;
            var life = _driver ? null : actor.GetComponent<NetLife>();
            var health = _driver ? _driver.Health.Snapshot : life.HealthSnapshot;
            var shield = _driver ? _driver.Shield?.Snapshot ?? default : life.ShieldSnapshot;
            var b = BeamState(boss); var settings = boss.Data.BeamSettings; var pose = BeamBossPosition(boss);
            Vector3 origin = BeamEye(boss);
            var target = capsule ? (Collider)capsule : actor.GetComponent<Collider>();
            s.beam = new[] { new D058QaBeam {
                phase = b.Phase.ToString(), state = (_driver ? boss.State : (SentinelState)boss.GetComponent<NetSentinel>().State).ToString(),
                start = b.StartTick, end = b.EndTick, discharge = b.DischargeId, pulse = b.PulseId, pulseTick = b.PulseTick,
                ox = b.Origin.x, oy = b.Origin.y, oz = b.Origin.z, dx = b.Direction.x, dy = b.Direction.y, dz = b.Direction.z,
                bx = pose.x, by = pose.y, bz = pose.z,
                distance = Vector3.Distance(origin, center), safe = BeamSafeZone.Resolve(UnityEngine.SceneManagement.SceneManager.GetActiveScene()).Contains(center),
                visible = target && AutoVisible(target, origin, boss.transform),
                targeted = s.authority && TargetIs(boss, actor),
                damage = settings.Damage, warning = settings.WarningSeconds, interval = settings.PulseInterval, cooldown = settings.CooldownSeconds,
                available = shield.Available, active = shield.Active, charges = shield.Charges, maximum = shield.Maximum,
                healthRevision = health.Revision, shieldRevision = shield.Revision, invulnerableUntil = health.InvulnerableUntil,
                cause = health.Cause.ToString(), rules = _driver ? _driver.Shield != null : life.ShieldRules != null,
                grace = s.authority && (_driver ? _driver.Life.HasGrace(s.simulationTime) : Field<PlayerLife>(life, "_life").HasGrace(s.simulationTime)) } };
        }
        private PlayerInputFrame BeamInput()
        {
            var boss = BeamBoss(); var player = _input ? LocalTransform() : null;
            float yaw = _input ? _input.Orientation.x : 0, pitch = 0;
            if (boss && player)
            {
                var direction = BeamEye(boss) - AutoEye(player);
                yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            }
            return new PlayerInputFrame(Vector2.zero, yaw, pitch, false, false, 0,
                selectedAbility: AbilityKind.BaseShot, shieldHeld: _beamHeld && Role == _operator);
        }
        private void BeamCommand(string label)
        {
            var s = Capture("");
            if (!s.ready || s.level != "N1" || _beamAction != null)
                throw new InvalidOperationException("QBeam: orden fuera de N1 preparado o con acción pendiente");
            if (label == "auto-beam-shield" && Role == _operator) _beamHeld = true;
            else if (s.authority && (label == "auto-beam-first" || label == "auto-beam-second" || label == "auto-beam-safe"))
            {
                if (s.beam[0].grace) throw new InvalidOperationException("QBeam: esperar gracia antes de exponer");
                if ((label == "auto-beam-safe" || label == "auto-beam-first") && _runner)
                    foreach (var p in NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid && p.Runner == _runner && p != BeamActor()))
                        PlaceBeamPlayer(new Vector3(8, 0, 3), p);
                if (label == "auto-beam-second" && !s.beam[0].active)
                    throw new InvalidOperationException("QBeam: Q aún no fue aceptada por la autoridad");
                // Las recargas pueden durar más que el tiempo de persecución hasta capturar.
                // Mantener distancia es preparación sintética; nunca se mueve al jefe.
                _beamPositioning = true;
                _beamSafe = label == "auto-beam-safe";
                _beamSightRequired = true;
                // Zona segura antes de las ráfagas: el jefe patrulla y la abertura del umbral
                // solo queda a la vista en parte del recorrido. Reintento acotado y FALLA explícito.
                if (_beamSafe) { _beamSafeUntil = Time.realtimeSinceStartupAsDouble + 25; PlaceBeamStandoff(tolerate: true); }
                else if (label == "auto-beam-first") PlaceBeamStandoff();
                _beamPulseBase = s.beam[0].pulse;
                if (label != "auto-beam-safe") { _beamAction = label; _beamLimit = Time.realtimeSinceStartupAsDouble + 25; }
            }
            else throw new InvalidOperationException("QBeam: orden/autoridad incorrecta " + label);
            Write(Capture(label));
        }
        private void PlaceBeamPlayer(Vector3 feet, NetPlayer peer = null)
        {
            if (_runner && !_runner.IsServer) throw new InvalidOperationException("QBeam: un proxy no puede colocar");
            var facing = BeamBoss().transform.position - feet; facing.y = 0;
            var pose = new Pose(feet, facing.sqrMagnitude > .001f ? Quaternion.LookRotation(facing) : Quaternion.identity);
            if (_driver)
            {
                if (!_driver.IsRestorePoseFree(pose)) throw new InvalidOperationException("QBeam: pose Offline ocupada " + feet);
                var composition = FindObjectsByType<Fracture.Offline.OfflineTargetComposition>().Single(c => c.IsReady);
                LocalTransform().GetComponent<FpsMotor>().Relocate(pose, _input, composition.CameraPivot);
            }
            else
            {
                var avatar = peer ? peer : BeamActor();
                if (!NetSpawnSelection.IsFreeForPlayer(pose, avatar.transform))
                    throw new InvalidOperationException("QBeam: pose Fusion ocupada " + feet);
                var motor = avatar.GetComponent<Fusion.NetworkCharacterController>();
                motor.Teleport(NetSpawnSelection.AvatarPosition(pose), pose.rotation);
                motor.Velocity = Vector3.zero; motor.Grounded = false;
            }
            UnityEngine.Physics.SyncTransforms();
            Debug.Log("[QA-QBeam-Placement] preparación_sintética;sin_restaurar_salud_ni_escudo;feet=" + feet);
        }
        private SentinelState BeamBossState(SentinelController boss)
            => _driver ? boss.State : (SentinelState)boss.GetComponent<NetSentinel>().State;
        // Mismo criterio horizontal que SentinelSensor: proximidad o cono de visión (con margen).
        private static bool BeamInView(SentinelController boss, Vector3 target)
        {
            var horizontal = target - boss.transform.position; horizontal.y = 0;
            var forward = boss.transform.forward; forward.y = 0;
            if (horizontal.magnitude <= boss.Data.ProximityRadius - .25f) return true;
            return forward.sqrMagnitude > 1e-6f && horizontal.sqrMagnitude > 1e-6f
                && Vector3.Angle(forward, horizontal) <= boss.Data.FieldOfViewDegrees * .5f - 10;
        }
        // 150f246: el aviso solo empieza con el objetivo en el cono frontal del jefe (GuardianBeamRules.Faces,
        // mismo frente horizontal que el sensor). Margen de 15° por la interpolación del Transform en el host.
        private static bool BeamFacing(SentinelController boss, Vector3 target)
        {
            var horizontal = target - boss.transform.position; horizontal.y = 0;
            var forward = boss.transform.forward; forward.y = 0;
            return forward.sqrMagnitude > 1e-6f && horizontal.sqrMagnitude > 1e-6f
                && Vector3.Angle(forward, horizontal) <= boss.Data.FieldOfViewDegrees * .5f - 15;
        }
        private SentinelController[] BeamOthers()
        {
            var boss = BeamBoss();
            return (_driver ? _driver.CaptureSentinels() : NetSentinel.All.ToArray())
                .Where(c => c && c != boss && (!_runner || c.GetComponent<NetSentinel>().Runner == _runner)
                    // D-062: un Centinela de emboscada dormido no percibe ni persigue (SetEncounterActive(false)).
                    && c.EncounterActive && BeamBossState(c) != SentinelState.Neutralized).ToArray();
        }
        // QBeam-08 Offline: la pose exterior en z=23 quedó al alcance del Centinela central (z≈28) y la
        // captura (cause=Sentinel) invalidó la ráfaga. Ningún Centinela normal puede estar cerca ni ver la pose.
        private static bool BeamUnwatched(SentinelController[] others, Bounds bounds, Transform actor)
        {
            foreach (var other in others)
            {
                var horizontal = bounds.center - other.transform.position; horizontal.y = 0;
                float distance = horizontal.magnitude;
                if (distance < Mathf.Max(7, other.Data.ProximityRadius + 3.5f)) return false;
                var forward = other.transform.forward; forward.y = 0;
                if (distance <= other.Data.DetectionRange + 1 && forward.sqrMagnitude > 1e-6f
                    && Vector3.Angle(forward, horizontal) <= other.Data.FieldOfViewDegrees * .5f + 10
                    && BeamClear(BeamEye(other), bounds, other, actor)) return false;
            }
            return true;
        }
        private bool BeamChasedByOther(Transform actor)
            => BeamOthers().Any(o => BeamBossState(o) == SentinelState.Chase && TargetIs(o, actor));
        private bool TryBeamStandoff(bool safe, bool requireSight, out Vector3 result, out string failure)
        {
            // Buscar desde la mayor distancia: centro real de la cápsula a <=10 m del ojo.
            // La pertenencia a la zona usa las mismas reglas que la simulación, sin límites seguros fijos.
            var boss = BeamBoss(); var actor = BeamTransform();
            var zones = BeamSafeZone.Resolve(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            var capsule = actor.GetComponent<CharacterController>();
            if (!capsule) throw new InvalidOperationException("QBeam FALLA: operador sin cápsula para validar pose/LOS");
            var eye = BeamEye(boss);
            float floorY = _driver ? actor.position.y : actor.position.y - NetSpawnSelection.AvatarCenterHeight;
            int tested = 0, wrongZone = 0, noFloor = 0, occupied = 0, outOfRange = 0, occluded = 0, capturable = 0;
            int outOfCone = 0, watched = 0;
            var others = BeamOthers();
            // Refugio tras la segunda ráfaga (segura, sin LOS): el jefe puede haber perseguido lejos de la
            // sala inicial (QBeam-08/09 Host: jefe en z≈22, zona segura z<11,7); el refugio no exige rango.
            bool refuge = safe && !requireSight;
            float farthest = refuge ? 30 : 9.75f, stride = refuge ? .5f : .25f;
            // La abertura del umbral exige poses seguras próximas, también si el jefe ya entró.
            // Primero las lejanas; nunca admitir captura ni relajar suelo, espacio o pertenencia.
            float minimum = safe ? 1.5f : 4;
            // Sin persecución previa, la pose segura debe poder adquirirse desde Patrol.
            bool needView = safe && requireSight && BeamBossState(boss) != SentinelState.Chase;
            int outOfView = 0, marginal = 0;
            int directions = safe && !refuge ? 144 : 72;
            // Ventana segura: primero poses cuya LOS resiste un desplazamiento lateral del ojo de ±0,4 m
            // (el jefe sigue en Chase y se mueve); QBeam-06 perdía LOS rasante cada pocos ticks.
            bool robustWanted = safe && requireSight;
            // QBeam-10: el jefe en Chase encara al operador (en la zona segura o junto a ella), así que el cono
            // actual casi nunca contiene poses exteriores. Primero se prefieren poses en el cono; si no hay,
            // cualquiera: en Chase el jefe gira hacia su objetivo y la recolocación por cara vigila el resto.
            for (int cone = safe ? 1 : 0; cone < 2; ++cone)
            for (int pass = robustWanted ? 0 : 1; pass < 2; ++pass)
            for (float distance = farthest; distance >= minimum; distance -= stride)
            for (int step = 0; step < directions; ++step)
            {
                float angle = ((step + 1) / 2) * (360f / directions) * (step % 2 == 0 ? -1 : 1);
                var feet = boss.transform.position + Quaternion.Euler(0, angle, 0) * boss.transform.forward * distance;
                feet.y = floorY;
                ++tested;
                if (!safe && (feet.x < -11 || feet.x > 11 || feet.z < 12.95f || feet.z > 23)) { ++wrongZone; continue; }
                var ground = UnityEngine.Physics.RaycastAll(feet + Vector3.up * .5f, Vector3.down, 1,
                    ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(actor)
                        && !h.collider.transform.IsChildOf(boss.transform)).OrderBy(h => h.distance).ToArray();
                if (ground.Length == 0 || ground[0].normal.y < .95f) { ++noFloor; continue; }
                feet = ground[0].point + Vector3.up * .02f;
                var facing = boss.transform.position - feet; facing.y = 0;
                var pose = new Pose(feet, Quaternion.LookRotation(facing));
                var position = _driver ? feet : NetSpawnSelection.AvatarPosition(pose);
                var bounds = capsule.bounds;
                bounds.center = position + pose.rotation * Quaternion.Inverse(actor.rotation) * (bounds.center - actor.position);
                if (zones.Contains(bounds.center) != safe) { ++wrongZone; continue; }
                float range = Vector3.Distance(eye, bounds.center);
                if ((!refuge && range > 10) || (safe && range < minimum)) { ++outOfRange; continue; }
                if (safe && boss.CanCatchTarget(actor, bounds.center)) { ++capturable; continue; }
                if (needView && !BeamInView(boss, position)) { ++outOfView; continue; }
                if (!safe && cone == 0 && !BeamFacing(boss, position)) { ++outOfCone; continue; }
                if (!BeamUnwatched(others, bounds, actor)) { ++watched; continue; }
                if (!(_driver ? _driver.IsRestorePoseFree(pose) : NetSpawnSelection.IsFreeForPlayer(pose, actor))) { ++occupied; continue; }
                if (requireSight && !BeamClear(eye, bounds, boss, actor)) { ++occluded; continue; }
                if (pass == 0)
                {
                    var side = Vector3.Cross(Vector3.up, bounds.center - eye); side.y = 0;
                    side = side.sqrMagnitude > 1e-6f ? side.normalized * .4f : Vector3.zero;
                    if (!BeamClear(eye + side, bounds, boss, actor) || !BeamClear(eye - side, bounds, boss, actor)) { ++marginal; continue; }
                }
                _beamRetreatAt = safe ? Mathf.Max(2, Mathf.Min(8, range - .5f)) : Mathf.Min(8, range - 1);
                result = feet; failure = null;
                return true;
            }
            result = default;
            failure = "QBeam FALLA: sin pose " + (safe ? "segura" : "exterior")
                + " libre con suelo" + (requireSight ? " y LOS al ojo" : " para retiro")
                + " a " + minimum + "–10 m; boss=" + boss.transform.position + "; eye=" + eye
                + "; actor=" + actor.position + "; floorY=" + floorY + "; tested=" + tested + "; wrongZone=" + wrongZone
                + "; noFloor=" + noFloor + "; occupied=" + occupied + "; outOfRange=" + outOfRange + "; occluded=" + occluded
                + "; capturable=" + capturable + "; outOfView=" + outOfView + "; marginal=" + marginal
                + "; outOfCone=" + outOfCone + "; watched=" + watched + "; bossState=" + BeamBossState(boss);
            return false;
        }
        // Mismo criterio que AutoVisible: sólidos anteriores a la entrada en la cápsula,
        // todas las capas, ignorando al jefe y la cápsula en su posición anterior.
        private static bool BeamClear(Vector3 eye, Bounds bounds, SentinelController boss, Transform actor)
        {
            var ray = bounds.center - eye;
            return bounds.IntersectRay(new Ray(eye, ray.normalized), out float entry)
                && !UnityEngine.Physics.RaycastAll(eye, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    .Any(h => !h.collider.transform.IsChildOf(boss.transform) && !h.collider.transform.IsChildOf(actor)
                        && h.distance < entry - .02f);
        }
        // tolerate: solo la ventana segura previa puede esperar a que la patrulla deje ver el umbral.
        private bool PlaceBeamStandoff(bool tolerate = false)
        {
            bool requireSight = _beamSightRequired;
            if (!TryBeamStandoff(_beamSafe, requireSight, out var feet, out var failure))
            {
                if (!tolerate || !_beamSafe || !requireSight || Time.realtimeSinceStartupAsDouble >= _beamSafeUntil)
                    throw new InvalidOperationException(failure + (tolerate ? "; espera agotada" : ""));
                _beamRetryAt = Time.realtimeSinceStartupAsDouble + .25;
                if (_beamWaitReason == null) Debug.Log("[QA-QBeam-Placement] esperando_pose_segura;" + failure);
                _beamWaitReason = failure;
                return false;
            }
            _beamWaitReason = null;
            PlaceBeamPlayer(feet);
            var b = Capture("").beam[0];
            // QBeam-10 Offline: el refugio (seguro, sin LOS) no tiene límite de rango; exigir ≤10 m aquí
            // rechazaba la pose recién aplicada (distance=18,5) aunque fuera idéntica a la candidata.
            if (b.safe != _beamSafe || (requireSight && !b.visible) || (requireSight && b.distance > 10)
                || (_beamSafe && (b.distance < 1.5f || BeamBoss().CanCatchTarget(BeamTransform(),
                    BeamTransform().GetComponent<CharacterController>().bounds.center))))
                throw new InvalidOperationException("QBeam FALLA: pose aplicada difiere de la candidata; expectedSafe=" + _beamSafe
                    + "; safe=" + b.safe + "; visible=" + b.visible + "; distance=" + b.distance
                    + "; actor=" + BeamTransform().position + "; eye=" + BeamEye(BeamBoss()));
            return true;
        }
        private void AdvanceBeamQa()
        {
            var s = Capture(""); if (!s.ready || s.beam.Length != 1) return;
            var b = s.beam[0];
            string observed = b.phase + "/" + b.discharge + "/" + b.pulse + "/" + b.healthRevision + "/" + b.shieldRevision
                + "/" + b.state + "/" + b.targeted + "/" + b.visible;
            if (_beamObserved != observed) { _beamObserved = observed; s.label = "beam-observed"; Write(s); }
            if (s.authority && _beamPositioning)
            {
                if (b.cause != "None" && b.cause != "Beam")
                    throw new InvalidOperationException("QBeam FALLA: daño/captura incidental; cause=" + b.cause
                        + "; pulse=" + b.pulse + "; phase=" + b.phase + "; distance=" + b.distance);
                // Solo retirar durante Idle/Cooldown. Aviso y ráfaga conservan la pose y el rayo fijo.
                var boss = BeamBoss();
                bool tolerate = _beamSafe && _beamSightRequired && Time.realtimeSinceStartupAsDouble < _beamSafeUntil;
                bool seek = _beamSafe && _beamSightRequired && b.state != "Chase" && !BeamInView(boss, BeamTransform().position);
                double now = Time.realtimeSinceStartupAsDouble;
                // Exterior: si el jefe persigue sin encarar la pose, el aviso no empezaría (150f246); recolocar
                // de frente, como mucho cada 0,5 s. Y retirarse si un Centinela normal persigue al operador.
                // Solo si sigue sin encarar 2 s seguidos: el jefe en Chase gira hacia su objetivo por sí mismo.
                bool unfaced = !_beamSafe && _beamSightRequired && _beamAction != null && b.state == "Chase"
                    && b.phase == "Idle" && !BeamFacing(boss, BeamTransform().position);
                if (!unfaced) _beamUnfacedSince = -1; else if (_beamUnfacedSince < 0) _beamUnfacedSince = now;
                bool front = unfaced && now - _beamUnfacedSince >= 2 && now >= _beamFrontRetryAt;
                if (front) _beamUnfacedSince = -1;
                bool chased = BeamChasedByOther(BeamTransform()) && now >= _beamFrontRetryAt;
                if ((_beamAction == null || b.pulse < _beamPulseBase + 2) && (b.phase == "Idle" || b.phase == "Cooldown")
                    && (!tolerate || now >= _beamRetryAt)
                    && (b.distance < _beamRetreatAt || b.safe != _beamSafe || seek || front || chased
                        || (_beamSightRequired && (b.distance > 10 || !b.visible))))
                {
                    if (front || chased) _beamFrontRetryAt = now + .5;
                    if (PlaceBeamStandoff(tolerate)) Write(Capture("beam-standoff"));
                }
            }
            if (Role == _operator && b.phase == "Warning")
            {
                string shot = b.active ? "shield" : "warning";
                if (_automatic.Add("beam-shot-" + shot)) StartCoroutine(BeamScreenshot(shot, true));
            }
            if (Role == _operator && b.pulse > 0 && _automatic.Add("beam-shot-flash")) StartCoroutine(BeamScreenshot("flash", false));
            if (_beamAction == null) return;
            if (Time.realtimeSinceStartupAsDouble > _beamLimit)
                throw new TimeoutException("QBeam FALLA: sin dos pulsos reales; acción=" + _beamAction
                    + "; pulsos=" + (b.pulse - _beamPulseBase) + "/2; state=" + b.state + "; targeted=" + b.targeted
                    + "; visible=" + b.visible + "; phase=" + b.phase + "; active=" + b.active + "; distance=" + b.distance);
            if (b.pulse < _beamPulseBase + 2) return;
            if (b.pulse != _beamPulseBase + 2) throw new InvalidOperationException("QBeam: pulsos saltados");
            string completed = _beamAction;
            _beamSafe = completed == "auto-beam-second";
            // La ventana segura ya se midió antes de las ráfagas. Tras la segunda solo hace falta
            // refugio libre y sin captura (sin LOS); el retiro sigue activo hasta cerrar el Player,
            // porque D058Qa.Closure.ps1 rechaza capturas posteriores.
            _beamSightRequired = !_beamSafe;
            PlaceBeamStandoff();
            _beamAction = null;
            Write(Capture("auto-done"));
            Write(Capture(completed + "-done")); // Confirmación propia: nunca reutilizar el auto-done anterior.
        }
        private IEnumerator BeamScreenshot(string name, bool warning)
        {
            yield return new WaitForEndOfFrame();
            // La marca corresponde al estado renderizado, no solo a una petición de captura.
            var s = Capture("beam-shot-" + name);
            if (!s.ready || (warning && (s.beam[0].phase != "Warning" || (name == "shield" && !s.beam[0].active))))
            { Fail(new InvalidOperationException("QBeam: aviso/escudo perdido antes de ScreenCapture")); yield break; }
            string path = Path.Combine(Path.GetDirectoryName(_control), "qbeam-" + Role.ToLowerInvariant() + "-" + name + ".png");
            if (!SafePath(path)) { Fail(new InvalidOperationException("QBeam: captura fuera de evidencia")); yield break; }
            // Captura síncrona del fotograma ya renderizado: CaptureScreenshot (asíncrona) falló en el Player D3D12.
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            try { File.WriteAllBytes(path, tex.EncodeToPNG()); }
            finally { Destroy(tex); }
            Write(s);
        }
    }
}
