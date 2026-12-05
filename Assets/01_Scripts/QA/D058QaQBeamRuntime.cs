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
        private bool _beamHeld, _beamPositioning, _beamSafe;
        private float _beamRetreatAt;
        private ulong _beamPulseBase;
        private double _beamLimit;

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
            var b = BeamState(boss); var settings = boss.Data.BeamSettings;
            Vector3 origin = BeamEye(boss);
            var target = capsule ? (Collider)capsule : actor.GetComponent<Collider>();
            s.beam = new[] { new D058QaBeam {
                phase = b.Phase.ToString(), state = (_driver ? boss.State : (SentinelState)boss.GetComponent<NetSentinel>().State).ToString(),
                start = b.StartTick, end = b.EndTick, discharge = b.DischargeId, pulse = b.PulseId, pulseTick = b.PulseTick,
                ox = b.Origin.x, oy = b.Origin.y, oz = b.Origin.z, dx = b.Direction.x, dy = b.Direction.y, dz = b.Direction.z,
                bx = boss.transform.position.x, by = boss.transform.position.y, bz = boss.transform.position.z,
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
                if (label == "auto-beam-first" && _runner)
                    foreach (var p in NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid && p.Runner == _runner && p != BeamActor()))
                        PlaceBeamPlayer(new Vector3(8, 0, 3), p);
                if (label == "auto-beam-second" && !s.beam[0].active)
                    throw new InvalidOperationException("QBeam: Q aún no fue aceptada por la autoridad");
                // Las recargas pueden durar más que el tiempo de persecución hasta capturar.
                // Mantener distancia es preparación sintética; nunca se mueve al jefe.
                _beamPositioning = true;
                _beamSafe = label == "auto-beam-safe";
                if (label != "auto-beam-second") PlaceBeamStandoff();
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
        private Vector3 BeamStandoff(bool safe)
        {
            // Buscar desde la mayor distancia: centro real de la cápsula a <=10 m del ojo.
            // La pertenencia a la zona usa las mismas reglas que la simulación, sin límites seguros fijos.
            var boss = BeamBoss(); var actor = BeamTransform();
            var zones = BeamSafeZone.Resolve(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            var capsule = actor.GetComponent<CharacterController>();
            if (!capsule) throw new InvalidOperationException("QBeam FALLA: operador sin cápsula para validar pose/LOS");
            var eye = BeamEye(boss);
            float floorY = _driver ? actor.position.y : actor.position.y - NetSpawnSelection.AvatarCenterHeight;
            int tested = 0, wrongZone = 0, noFloor = 0, occupied = 0, outOfRange = 0, occluded = 0;
            // Barrido completo cada 5 grados y 25 cm; primero delante del jefe para conservar Chase.
            for (float distance = 9.75f; distance >= 4; distance -= .25f)
            for (int step = 0; step < 72; ++step)
            {
                float angle = ((step + 1) / 2) * 5 * (step % 2 == 0 ? -1 : 1);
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
                if (range > 10) { ++outOfRange; continue; }
                if (!(_driver ? _driver.IsRestorePoseFree(pose) : NetSpawnSelection.IsFreeForPlayer(pose, actor))) { ++occupied; continue; }
                var ray = bounds.center - eye;
                // Mismo criterio que AutoVisible: sólidos anteriores a la entrada en la cápsula,
                // todas las capas, ignorando al jefe y la cápsula en su posición anterior.
                if (!bounds.IntersectRay(new Ray(eye, ray.normalized), out float entry)
                    || UnityEngine.Physics.RaycastAll(eye, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore)
                        .Any(h => !h.collider.transform.IsChildOf(boss.transform) && !h.collider.transform.IsChildOf(actor)
                            && h.distance < entry - .02f)) { ++occluded; continue; }
                _beamRetreatAt = Mathf.Min(8, range - 1);
                return feet;
            }
            throw new InvalidOperationException("QBeam FALLA: sin pose " + (safe ? "segura" : "exterior")
                + " libre con suelo y LOS al ojo a 4–10 m; boss=" + boss.transform.position + "; eye=" + eye
                + "; actor=" + actor.position + "; floorY=" + floorY + "; tested=" + tested + "; wrongZone=" + wrongZone
                + "; noFloor=" + noFloor + "; occupied=" + occupied + "; outOfRange=" + outOfRange + "; occluded=" + occluded);
        }
        private void PlaceBeamStandoff()
        {
            PlaceBeamPlayer(BeamStandoff(_beamSafe));
            var b = Capture("").beam[0];
            if (b.safe != _beamSafe || !b.visible || b.distance > 10)
                throw new InvalidOperationException("QBeam FALLA: pose aplicada difiere de la candidata; expectedSafe=" + _beamSafe
                    + "; safe=" + b.safe + "; visible=" + b.visible + "; distance=" + b.distance
                    + "; actor=" + BeamTransform().position + "; eye=" + BeamEye(BeamBoss()));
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
                if ((_beamAction == null || b.pulse < _beamPulseBase + 2) && (b.phase == "Idle" || b.phase == "Cooldown")
                    && (b.distance < _beamRetreatAt || b.distance > 10 || !b.visible || b.safe != _beamSafe))
                {
                    PlaceBeamStandoff();
                    Write(Capture("beam-standoff"));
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
            PlaceBeamStandoff(); // Retiro inmediato también tras la segunda ráfaga.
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
