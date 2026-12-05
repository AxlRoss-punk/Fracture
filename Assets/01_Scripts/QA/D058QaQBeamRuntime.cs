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
        private bool _beamHeld;
        private ulong _beamPulseBase;
        private double _beamLimit;

        private SentinelController BeamBoss() => (_driver ? _driver.CaptureSentinels() : NetSentinel.All.ToArray())
            .SingleOrDefault(c => c && c.Id.Value == 1002 && (!_runner || c.GetComponent<NetSentinel>().Runner == _runner));
        private NetPlayer BeamActor() => NetPlayer.All.SingleOrDefault(p => p && p.Object && p.Object.IsValid && p.Runner == _runner
            && p.HasInputAuthority == (_operator == Role));
        private Transform BeamTransform() => _driver ? Field<PlayerInputReader>(_driver, "_input").transform : BeamActor()?.transform;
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
            var eye = Field<Transform>(boss, "_beamOrigin");
            Vector3 origin = eye ? eye.position : boss.transform.position + Vector3.up * boss.Data.EyeHeight;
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
                var direction = boss.transform.position + Vector3.up * boss.Data.EyeHeight - AutoEye(player);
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
                // La segunda orden conserva la pose exterior y la persecución de la primera.
                if (label != "auto-beam-second")
                    PlaceBeamPlayer(label == "auto-beam-first" ? new Vector3(-7.25f, 0, 12.95f) : new Vector3(-7.25f, 0, 4.7f));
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
        private Vector3 BeamStandoff()
        {
            // Retiro único al acabar la primera ráfaga, sin refugio ni pérdida voluntaria de Chase.
            // Se prueban poses sobre suelo real a 6,5 / 5 / 4 m, sin mover al jefe ni abrir barreras.
            var boss = BeamBoss(); var actor = BeamTransform();
            foreach (float distance in new[] { 6.5f, 5, 4 })
            foreach (var angle in new[] { 0f, 30, -30, 60, -60 })
            {
                var feet = boss.transform.position + Quaternion.Euler(0, angle, 0) * boss.transform.forward * distance;
                feet.y = 0;
                if (feet.x < -11 || feet.x > 11 || feet.z < 12.95f || feet.z > 23) continue;
                var pose = new Pose(feet, Quaternion.identity);
                if (!(_driver ? _driver.IsRestorePoseFree(pose) : NetSpawnSelection.IsFreeForPlayer(pose, actor))) continue;
                if (!UnityEngine.Physics.Raycast(feet + Vector3.up * .3f, Vector3.down, .6f, ~0, QueryTriggerInteraction.Ignore)) continue;
                Vector3 eye = boss.transform.position + Vector3.up * boss.Data.EyeHeight;
                var ray = feet + Vector3.up - eye;
                if (UnityEngine.Physics.RaycastAll(eye, ray.normalized, ray.magnitude, boss.Data.OccluderMask, QueryTriggerInteraction.Ignore)
                    .Any(h => !h.collider.transform.IsChildOf(boss.transform) && !h.collider.transform.IsChildOf(actor))) continue;
                return feet;
            }
            throw new InvalidOperationException("QBeam: sin pose estable exterior visible a 4–6,5 m; FALLA, requiere alternativa de colocación validada en build");
        }
        private void AdvanceBeamQa()
        {
            var s = Capture(""); if (!s.ready || s.beam.Length != 1) return;
            var b = s.beam[0];
            string observed = b.phase + "/" + b.discharge + "/" + b.pulse + "/" + b.healthRevision + "/" + b.shieldRevision
                + "/" + b.state + "/" + b.targeted + "/" + b.visible;
            if (_beamObserved != observed) { _beamObserved = observed; s.label = "beam-observed"; Write(s); }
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
            if (completed == "auto-beam-first") PlaceBeamPlayer(BeamStandoff());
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
