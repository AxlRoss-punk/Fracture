using Fracture.Contracts;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Junto a OfflineWindComposition; usa el ID del resultado, sin otro raycast.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineWindAbilityVfx : MonoBehaviour
    {
        private OfflineWindComposition _wind;
        // Evento vivo: su primer resultado sí es nuevo. El dominio no vuelve a emitir historia al enlazar.
        private readonly AbilityVfxCursor _cursor = new AbilityVfxCursor(suppressInitial: false);
        private void OnEnable()
        {
            OnDisable();
            _cursor.Reset(); _wind = GetComponent<OfflineWindComposition>();
            if (_wind) _wind.Resolved += OnResult;
        }
        private void OnResult(WindResolution result)
        {
            if (!_wind || !_wind.IsReady || result.Reason != WindReason.Accepted
                || !_cursor.Observe(result.Command.Epoch, result.Command.Sequence)) return;
            var config = WindSceneConfig.FindFor(gameObject.scene);
            int index = result.Command.Target - 1;
            if (!config) return;
            var bodies = config.OfflineBodies;
            if (index < 0 || index >= bodies.Length) return;
            AbilityVfx.Emit(AbilityKind.Wind, bodies[index]);
        }
        private void OnDisable()
        {
            if (_wind) _wind.Resolved -= OnResult;
            _wind = null; _cursor.Reset();
        }
    }
}
