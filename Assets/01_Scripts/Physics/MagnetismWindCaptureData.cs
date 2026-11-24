using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    public readonly struct WindCaptureSample
    {
        public readonly EntityId Body;
        public readonly ulong Generation, Tick;
        public readonly Vector3 Acceleration;
        public WindCaptureSample(EntityId body, ulong generation, ulong tick, Vector3 acceleration)
        { Body = body; Generation = generation; Tick = tick; Acceleration = acceleration; }
    }

    public readonly struct WindCaptureSettings
    {
        public readonly float MinProjectedAcceleration, MinApproachSpeed;
        public bool IsValid => WindSettings.Positive(MinProjectedAcceleration) && WindSettings.Positive(MinApproachSpeed);
        public WindCaptureSettings(float acceleration, float speed)
        {
            MinProjectedAcceleration = acceleration; MinApproachSpeed = speed;
            if (!IsValid) throw new ArgumentException("Umbrales de captura con viento inválidos.");
        }
        public bool Accepts(in MagneticBodySample piece, Vector3 anchor, ulong tick)
        {
            var wind = piece.Wind;
            Vector3 direction = anchor - piece.Position;
            if (!IsValid || !piece.Entity.IsValid || piece.Generation == 0 || wind.Body != piece.Entity
                || wind.Generation != piece.Generation || wind.Tick != tick || !WindSettings.Finite(wind.Acceleration)
                || direction.sqrMagnitude < .000001f) return false;
            direction.Normalize();
            return Vector3.Dot(wind.Acceleration, direction) >= MinProjectedAcceleration
                && Vector3.Dot(piece.Velocity, direction) >= MinApproachSpeed;
        }
    }

    [CreateAssetMenu(menuName = "Fracture/Magnetism Wind Capture Data")]
    public sealed class MagnetismWindCaptureData : ScriptableObject
    {
        [SerializeField, Min(.01f)] private float _minProjectedAcceleration = 4f;
        [SerializeField, Min(.01f)] private float _minApproachSpeed = 1f;
        public bool IsValid => WindSettings.Positive(_minProjectedAcceleration) && WindSettings.Positive(_minApproachSpeed);
        public WindCaptureSettings Settings => new WindCaptureSettings(_minProjectedAcceleration, _minApproachSpeed);
    }
}
