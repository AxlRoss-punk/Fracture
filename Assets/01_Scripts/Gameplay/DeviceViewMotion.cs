using System;
using UnityEngine;

namespace Fracture.Gameplay
{
    public readonly struct DeviceViewPose
    {
        public readonly Vector3 Position, Rotation;
        public DeviceViewPose(Vector3 position, Vector3 rotation) { Position = position; Rotation = rotation; }
    }

    /// <summary>Cálculo puro, relativo a la pose de montaje. La velocidad está en ejes horizontales del jugador.</summary>
    public sealed class DeviceViewMotion
    {
        private Vector3 _velocity;
        private double _stepPhase, _breathPhase;
        private float _lowered, _pulseAge = float.MaxValue;

        public void Reset()
        { _velocity = default; _stepPhase = _breathPhase = 0; _lowered = 0; _pulseAge = float.MaxValue; }
        public void Confirm() => _pulseAge = 0f;

        public DeviceViewPose Step(Vector3 localVelocity, bool downed, float delta, DeviceViewSettings data)
        {
            if (data == null || !data.IsValid || !DeviceViewSettings.Finite(delta) || delta < 0f) return default;
            if (!DeviceViewSettings.Finite(localVelocity)) localVelocity = Vector3.zero;
            localVelocity.y = 0f; // saltar/caer no son pasos
            if (downed) { localVelocity = Vector3.zero; _pulseAge = float.MaxValue; }
            float blend = (float)(1 - Math.Exp(-data.VelocityResponse * delta));
            _velocity += (localVelocity - _velocity) * blend;
            float speed = (float)Math.Sqrt((double)_velocity.x * _velocity.x + (double)_velocity.z * _velocity.z);
            float moving = Clamp01(speed / data.WalkSpeed);
            float running = Clamp01((speed - data.WalkSpeed) / (data.RunSpeed - data.WalkSpeed));
            float frequency = Lerp(data.WalkFrequency, data.RunFrequency, running);
            _stepPhase = (_stepPhase + delta * frequency * moving * Math.PI * 2) % (Math.PI * 2);
            _breathPhase = (_breathPhase + delta * data.BreathFrequency * Math.PI * 2) % (Math.PI * 2);
            _lowered = MoveTowards(_lowered, downed ? 1f : 0f, delta / data.LowerSeconds);
            float visible = 1f - _lowered;
            var wave = new Vector3((float)Math.Sin(_stepPhase), (float)Math.Sin(_stepPhase * 2), (float)Math.Cos(_stepPhase));
            Vector3 position = Vector3.Scale(Lerp(data.WalkPosition, data.RunPosition, running), wave) * moving;
            Vector3 rotation = Vector3.Scale(Lerp(data.WalkRotation, data.RunRotation, running), wave) * moving;
            float breath = (float)Math.Sin(_breathPhase) * (1f - moving);
            position += data.BreathPosition * breath;
            rotation += data.BreathRotation * breath;
            float pulse = PulseWeight(_pulseAge, data.PulseSeconds);
            position += data.PulsePosition * pulse;
            rotation += data.PulseRotation * pulse;
            _pulseAge = Math.Min(data.PulseSeconds, _pulseAge + delta);
            return new DeviceViewPose(position * visible + data.DownedPosition * _lowered,
                rotation * visible + data.DownedRotation * _lowered);
        }

        // Ataque inmediato, retorno cúbico sin sumar pulsos: amplitud siempre acotada.
        public static float PulseWeight(float age, float duration)
        {
            if (!DeviceViewSettings.Finite(age) || !DeviceViewSettings.Finite(duration) || age < 0 || duration <= 0) return 0f;
            float remaining = 1f - Clamp01(age / duration);
            return remaining * remaining * remaining;
        }
        public static float SnapRemaining(float age, float duration) => PulseWeight(age, duration);
        private static float Clamp01(float n) => Math.Max(0f, Math.Min(1f, n));
        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        private static float MoveTowards(float a, float b, float step) => a < b ? Math.Min(a + step, b) : Math.Max(a - step, b);
    }
}
