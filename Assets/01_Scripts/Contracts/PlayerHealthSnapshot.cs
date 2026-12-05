using System;

namespace Fracture.Contracts
{
    public enum PlayerDamageCause { None, Sentinel, Contact, Void, Beam }
    public enum CampaignRecoveryCause { None, TeamDown, LevelRestart }
    public readonly struct PlayerHealthSnapshot
    {
        public PlayerId Player { get; }
        public float Health { get; }
        public float Maximum { get; }
        public ulong Revision { get; }
        public PlayerDamageCause Cause { get; }
        public double InvulnerableUntil { get; }
        public PlayerHealthSnapshot(PlayerId player, float health, float maximum, ulong revision,
            PlayerDamageCause cause, double until)
        { Player = player; Health = health; Maximum = maximum; Revision = revision; Cause = cause; InvulnerableUntil = until; }
    }
    public readonly struct PlayerHealthSettings
    {
        public float Maximum { get; }
        public float CaptureDamage { get; }
        public float CaptureInterval { get; }
        public float Invulnerability { get; }
        public float IndividualHealth { get; }
        public float DownedSeconds { get; }
        public float GraceSeconds { get; }
        public float GameOverSeconds { get; }
        public PlayerHealthSettings(float maximum, float captureDamage, float captureInterval, float invulnerability,
            float individualHealth, float downedSeconds, float graceSeconds, float gameOverSeconds)
        {
            foreach (float value in new[] { maximum, captureDamage, captureInterval, invulnerability,
                individualHealth, downedSeconds, graceSeconds, gameOverSeconds })
                if (!float.IsFinite(value) || value <= 0) throw new ArgumentException("Balance de salud inválido.");
            if (individualHealth > maximum) throw new ArgumentException("Salud de reaparición superior al máximo.");
            Maximum = maximum; CaptureDamage = captureDamage; CaptureInterval = captureInterval;
            Invulnerability = invulnerability; IndividualHealth = individualHealth; DownedSeconds = downedSeconds;
            GraceSeconds = graceSeconds; GameOverSeconds = gameOverSeconds;
        }
        public ulong CombineSignature(ulong previous)
        {
            ulong hash = previous;
            foreach (char c in "fracture/d058/health/B5.1") hash = unchecked((hash ^ c) * 1099511628211UL);
            foreach (float value in new[] { Maximum, CaptureDamage, CaptureInterval, Invulnerability,
                IndividualHealth, DownedSeconds, GraceSeconds, GameOverSeconds, 1.5f, 4f })
                hash = unchecked((hash ^ BitConverter.ToUInt32(BitConverter.GetBytes(value), 0)) * 1099511628211UL);
            return hash == 0 ? 1 : hash;
        }
        public static ulong CombineHazardSignature(ulong hash, PlayerDamageCause cause, float damage, float interval)
        {
            foreach (uint value in new[] { (uint)cause, BitConverter.ToUInt32(BitConverter.GetBytes(damage), 0),
                BitConverter.ToUInt32(BitConverter.GetBytes(interval), 0) }) hash = unchecked((hash ^ value) * 1099511628211UL);
            return hash == 0 ? 1 : hash;
        }
    }
}
