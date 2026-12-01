using Fracture.Contracts;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Opt-in en cada objeto Offline afectable (incluidos Centinelas). Solo escucha confirmaciones.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineAbilityVfx : MonoBehaviour
    {
        private ManipulableBody _body;
        private IMagneticStateSource _magnetic;
        private readonly AbilityVfxHistory _history = new AbilityVfxHistory();
        private void OnEnable()
        {
            OnDisable();
            _history.Reset();
            _body = GetComponent<ManipulableBody>();
            if (_body) _body.ManipulationAccepted += OnAccepted;
            foreach (var component in GetComponents<MonoBehaviour>())
                if (component is IMagneticStateSource source) { _magnetic = source; break; }
            if (_magnetic == null) return;
            _history.ObserveMagnetism(0, _magnetic.Polarity);
            _magnetic.StateChanged += OnMagnetism;
        }
        private void OnAccepted(ManipulationCapabilities kind)
        {
            // El evento procede del cuerpo que ya aceptó, nunca de la selección actual del jugador.
            if (kind == ManipulationCapabilities.Push) AbilityVfx.Emit(AbilityKind.Push, this);
            else if (kind == ManipulationCapabilities.Gravity) AbilityVfx.Emit(AbilityKind.Gravity, this);
        }
        private void OnMagnetism(MagneticPolarity sign, bool attached)
        {
            if (_history.ObserveMagnetism(0, sign)) AbilityVfx.Emit(AbilityKind.Magnetism, this);
        }
        private void OnDisable()
        {
            if (_body) _body.ManipulationAccepted -= OnAccepted;
            if (_magnetic != null) _magnetic.StateChanged -= OnMagnetism;
            _body = null; _magnetic = null; _history.Reset();
        }
    }
}
