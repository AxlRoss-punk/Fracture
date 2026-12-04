using System;
using Fracture.Contracts;

namespace Fracture.Gameplay
{
    /// <summary>Estado de camuflaje de un jugador. Valor copiado por la autoridad; la revisión sube al cambiar el estado.</summary>
    public readonly struct CamouflageState : IEquatable<CamouflageState>
    {
        public readonly CamouflageStatus Status;
        public readonly double Inside, Lock;
        public readonly ulong Revision;
        public CamouflageState(CamouflageStatus status, double inside, double lockRemaining, ulong revision)
        { Status = status; Inside = inside; Lock = lockRemaining; Revision = revision; }
        public bool Camouflaged => Status == CamouflageStatus.Camouflaged;
        public bool Equals(CamouflageState o) => Status == o.Status && Inside.Equals(o.Inside) && Lock.Equals(o.Lock) && Revision == o.Revision;
        public override bool Equals(object obj) => obj is CamouflageState o && Equals(o);
        public override int GetHashCode() => (int)Status ^ Revision.GetHashCode();
    }

    /// <summary>Reglas puras B7: 1 s quieto o lento dentro del volumen; salir, correr o disparar lo rompe.</summary>
    public static class CamouflageRules
    {
        public static CamouflageState Step(in CamouflageSettings settings, in CamouflageState state,
            in CamouflageSample sample, float deltaTime)
        {
            if (!float.IsFinite(deltaTime) || deltaTime < 0) throw new ArgumentException("Paso inválido.", nameof(deltaTime));
            double inside = 0, lockRemaining = state.Lock - deltaTime;
            if (lockRemaining <= 1e-6) lockRemaining = 0d; // residuo float de 50 pasos de 0,02
            CamouflageStatus status;
            if (sample.Fired) { lockRemaining = settings.FireLockSeconds; status = sample.InVolume ? CamouflageStatus.Exposed : CamouflageStatus.Outside; }
            else if (!sample.InVolume) status = CamouflageStatus.Outside;
            else if (sample.Sprinting || !float.IsFinite(sample.HorizontalSpeed) || sample.HorizontalSpeed > settings.MaxSpeed
                || lockRemaining > 0d)
                status = CamouflageStatus.Exposed;
            else
            {
                inside = state.Inside + deltaTime;
                status = Elapsed(inside, settings.EnterSeconds) ? CamouflageStatus.Camouflaged : CamouflageStatus.Exposed;
            }
            ulong revision = status == state.Status ? state.Revision : checked(state.Revision + 1);
            return new CamouflageState(status, inside, lockRemaining, revision);
        }

        public static CamouflageEffect EffectFor(in CamouflageSettings settings, CamouflageStatus status)
            => status == CamouflageStatus.Camouflaged ? settings.Effect : CamouflageEffect.None;

        // Igual que SentinelBrain: el error de DeltaTime float acumulado no debe retrasar un paso.
        private static bool Elapsed(double elapsed, float duration)
            => elapsed + Math.Max(1d, duration) * 0.0000001d >= duration;
    }
}
