using System;
using UnityEngine;

namespace Fracture.Contracts
{
    public readonly struct BaseShotSettings
    {
        public float Range { get; }
        public float Interval { get; }
        public float Impulse { get; }
        public float MaxMass { get; }
        public float MaxSpeed { get; }
        public BaseShotSettings(float range, float interval, float impulse, float maxMass, float maxSpeed)
        {
            foreach (float value in new[] { range, interval, impulse, maxMass, maxSpeed })
                if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f) throw new ArgumentException("Disparo base inválido.");
            Range = range; Interval = interval; Impulse = impulse; MaxMass = maxMass; MaxSpeed = maxSpeed;
        }
    }
    public enum BaseShotReason { Invalid, Accepted, Cooldown, Obsolete, Inactive }
    public readonly struct BaseShotResult
    {
        public BaseShotReason Reason { get; }
        public Vector3 Point { get; }
        public bool Stunned { get; }
        public bool Accepted => Reason == BaseShotReason.Accepted;
        public BaseShotResult(BaseShotReason reason, Vector3 point = default, bool stunned = false)
        { Reason = reason; Point = point; Stunned = stunned; }
    }
    public interface IBaseShotWorld
    {
        bool IsConfigured { get; }
        BaseShotResult Fire(Vector3 origin, Vector3 direction, in BaseShotSettings settings,
            in CampaignActionContext context, in SimulationStep step);
    }
    public interface IBaseShotFeedbackSource
    {
        event Action<BaseShotResult, Vector3> BaseShotResolved;
    }
    public interface IStunStateSource
    {
        bool IsStunned { get; }
        event Action<bool> StunStateChanged;
    }
    public readonly struct SentinelStunSnapshot
    {
        public ulong ExpiresTick { get; }
        public ulong ImmuneUntilTick { get; }
        public SentinelStunSnapshot(ulong expires, ulong immune) { ExpiresTick = expires; ImmuneUntilTick = immune; }
        public bool IsStunned(ulong tick) => ExpiresTick > tick;
    }
}
