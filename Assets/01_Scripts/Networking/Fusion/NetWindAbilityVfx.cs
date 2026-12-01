using Fracture.Contracts;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Opt-in junto a NetWindWorld. Consume identidades existentes, también las del compañero.</summary>
    [DisallowMultipleComponent]
    public sealed class NetWindAbilityVfx : MonoBehaviour
    {
        private NetWindWorld _world;
        private readonly AbilityVfxCursor _cursor = new AbilityVfxCursor();
        private void Awake() => _world = GetComponent<NetWindWorld>();
        private void LateUpdate()
        {
            if (!_world || !_world.Object || !_world.Object.IsValid || !_world.IsReady)
            { _cursor.Reset(); return; }
            ulong newest = 0;
            foreach (var current in _world.Currents)
                if (current.Epoch == _world.Epoch && current.Effect > newest) newest = current.Effect;
            ulong previous = _cursor.Version;
            // Una sola observación por snapshot: no emitir el segundo slot de una entrada tardía.
            if (!_cursor.Observe(_world.Epoch, newest)) return;
            foreach (var current in _world.Currents)
            {
                if (current.Effect <= previous || !current.IsCurrent(_world.Epoch, _world.SnapshotTick)) continue;
                // Tras un atasco de transporte no convertir una corriente vieja en un inicio reciente.
                double age = ((double)_world.Runner.Tick.Raw - current.StartTick) * _world.StepSeconds;
                if (!AbilityVfxCue.IsFresh(age)) continue;
                if (_world.Runner.TryFindObject(current.Body, out var body)) AbilityVfx.Emit(AbilityKind.Wind, body);
            }
        }
        private void OnDisable() => _cursor.Reset();
    }
}
