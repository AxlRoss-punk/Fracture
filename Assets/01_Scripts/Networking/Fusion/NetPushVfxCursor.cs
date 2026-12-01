using System;
using Fracture.UI;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Lógica de presentación de Empuje compartida por host y proxies, sin runner ni predicción.</summary>
    public sealed class NetPushVfxCursor
    {
        private readonly AbilityVfxCursor _confirmations = new AbilityVfxCursor();
        public void Reset() => _confirmations.Reset();

        public bool Observe(ulong restartCount, int readyTick, int nowTick, float tickDelta,
            float cooldown, bool targetValid)
        {
            // Consumir incluso un destino desaparecido o una confirmación antigua: resolverlos después
            // no debe resucitar el pulso. Cero (reinicio) y los retrocesos no rearman una versión anterior.
            if (!_confirmations.Observe(restartCount, (ulong)Math.Max(0, readyTick))) return false;
            if (!targetValid || float.IsNaN(tickDelta) || float.IsInfinity(tickDelta) || tickDelta <= 0
                || float.IsNaN(cooldown) || float.IsInfinity(cooldown) || cooldown < 0) return false;
            // ReadyTick incluye la recarga. Recuperar el tick de uso con precisión de un tick;
            // no usar LastResultTick, que también cambia ante rechazos y otras habilidades.
            double confirmationTick = Math.Round(readyTick - (double)cooldown / tickDelta);
            return AbilityVfxCue.IsFresh((nowTick - confirmationTick) * tickDelta);
        }
    }
}
