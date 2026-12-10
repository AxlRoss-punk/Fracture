using UnityEngine;

namespace Fracture.UI
{
    public enum FootstepEvent { None, Walk, Run, Jump, Land }

    /// <summary>
    /// D-069c: cadencia de pasos a partir del movimiento de la vista del jugador local. Pura y sin estado de Unity:
    /// la misma en 1P y 2P (cada máquina oye sus propios pasos). Teletransportes y reapariciones se ignoran.
    /// </summary>
    public struct FootstepCadence
    {
        public const float MinSpeed = 1.2f, MaxSpeed = 14f, RunSpeed = 5.75f;
        public const float WalkStride = 2.1f, RunStride = 2.6f;
        public const float JumpSpeed = 2.5f, FallSpeed = -3f, TeleportDistance = 3f;
        private bool _started, _airborne, _falling;
        private int _rising, _dropping;
        private Vector3 _last;
        private float _distance, _airTime;

        public void Reset() { _started = false; _airborne = false; _falling = false; _distance = 0; _rising = _dropping = 0; }

        public FootstepEvent Step(Vector3 position, float deltaTime)
        {
            if (deltaTime <= 0f) return FootstepEvent.None;
            if (!_started || (position - _last).sqrMagnitude > TeleportDistance * TeleportDistance)
            {
                _started = true; _last = position; _airborne = false; _falling = false; _distance = 0;
                return FootstepEvent.None;
            }
            Vector3 delta = position - _last; _last = position;
            float vertical = delta.y / deltaTime;
            float horizontal = new Vector2(delta.x, delta.z).magnitude;
            float speed = horizontal / deltaTime;
            // Dos fotogramas seguidos: un escalón (pico de un fotograma) no es un salto ni una caída.
            _rising = vertical > JumpSpeed ? _rising + 1 : 0;
            _dropping = vertical < FallSpeed ? _dropping + 1 : 0;
            if (!_airborne && _rising >= 2) { _airborne = true; _falling = false; _distance = 0; _airTime = 0; return FootstepEvent.Jump; }
            if (_dropping >= 2) { if (!_airborne) _airTime = 0; _airborne = true; _falling = true; return FootstepEvent.None; }
            if (_rising > 0 || _dropping > 0) return FootstepEvent.None;
            if (_airborne)
            {
                _airTime += deltaTime;
                if (vertical < -1f) _falling = true;
                // Plataforma o ascensor: sin caída en 2 s y quieto en vertical, vuelve al suelo sin sonido.
                if (!_falling && _airTime > 2f && Mathf.Abs(vertical) < .5f) { _airborne = false; return FootstepEvent.None; }
                if (_falling && vertical > -.5f)
                {
                    _airborne = false; _falling = false; _distance = 0;
                    return FootstepEvent.Land;
                }
                return FootstepEvent.None;
            }
            if (speed < MinSpeed || speed > MaxSpeed) { _distance = 0; return FootstepEvent.None; }
            bool running = speed > RunSpeed;
            _distance += horizontal;
            if (_distance < (running ? RunStride : WalkStride)) return FootstepEvent.None;
            _distance = 0;
            return running ? FootstepEvent.Run : FootstepEvent.Walk;
        }
    }

    /// <summary>D-069c: reproduce pasos, salto y aterrizaje siguiendo la cámara principal mientras se juega
    /// (cursor capturado). Se crea sola una vez por ejecución.</summary>
    public sealed class FootstepAudio : MonoBehaviour
    {
        private FootstepCadence _cadence;
        private Camera _camera;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (Application.isBatchMode || FindAnyObjectByType<FootstepAudio>()) return;
            var go = new GameObject("Pasos_Jugador");
            DontDestroyOnLoad(go);
            go.AddComponent<FootstepAudio>();
        }

        private void Update()
        {
            Camera camera = Camera.main;
            if (camera != _camera) { _camera = camera; _cadence.Reset(); }
            if (!_camera || Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0f) { _cadence.Reset(); return; }
            switch (_cadence.Step(_camera.transform.position, Time.deltaTime))
            {
                case FootstepEvent.Walk: ProvisionalSounds.PlayStep(SoundCue.Footstep, .55f, Random.Range(.9f, 1.1f)); break;
                case FootstepEvent.Run: ProvisionalSounds.PlayStep(SoundCue.Footstep, .8f, Random.Range(1f, 1.18f)); break;
                case FootstepEvent.Jump: ProvisionalSounds.PlayStep(SoundCue.Jump, .8f, Random.Range(.95f, 1.05f)); break;
                case FootstepEvent.Land: ProvisionalSounds.PlayStep(SoundCue.Land, 1f, Random.Range(.92f, 1.04f)); break;
            }
        }
    }
}
