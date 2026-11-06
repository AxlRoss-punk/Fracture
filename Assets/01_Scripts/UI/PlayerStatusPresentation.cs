using System;
using Fracture.Contracts;

namespace Fracture.UI
{
    public static class PlayerStatusPresentation
    {
        public static string Format(PlayerLifeSnapshot life, MissionSnapshot mission, RetrySnapshot retry, double now)
        {
            if (mission.IsCompleted)
                return "Misión completada — " + MissionClock(mission.MissionTime) + " — Pulsa R para jugar de nuevo";
            string status = life.RespawnBlocked ? "Reaparición bloqueada — mantén R 4 s para reiniciar"
                : life.State == PlayerLifeState.Downed ? "Derribado — reapareciendo…"
                : life.GraceUntil > now ? "Protegido" : string.Empty;
            if (!retry.IsHeld || retry.Consumed) return status;
            string hint = retry.HeldSeconds + 0.000001d >= retry.CheckpointSeconds
                ? "Suelta: volver al checkpoint / Mantén: reiniciar misión"
                : "Mantén R: volver al checkpoint / Mantén: reiniciar misión";
            string progress = hint + " (" + HudPresentation.DecimalSeconds(retry.HeldSeconds)
                + " / " + HudPresentation.DecimalSeconds(retry.RestartSeconds) + " s)";
            return string.IsNullOrEmpty(status) ? progress : status + "\n" + progress;
        }

        public static string MissionClock(double seconds)
        {
            long total = (long)Math.Max(0d, seconds);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
    }
}
