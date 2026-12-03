using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Vista por eventos; no consulta simulación ni entrada en Update.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismHudView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        [SerializeField] private NextStepView _nextStep;
        private bool _available;
        private AbilityKind _selected;
        private MagneticPolarity _sign = MagneticPolarity.Positive;
        private MagnetismState _state;
        private string _message = string.Empty;
        private string _locked = string.Empty;
        private bool _bossPermissions;
        public void SetBossPermissions(AbilityPermissionSnapshot state)
        { _bossPermissions = true; _locked = BossProgressionPresentation.LockedText(state, AbilityKind.Magnetism); Render(); }
        public void SetDevice(DeviceAssemblySnapshot state)
        { if (!_bossPermissions) { _locked = DevicePresentation.LockedText(state, AbilityKind.Magnetism); Render(); } }

        public void SetAvailable(bool available)
        {
            _available = available;
            if (!available)
            {
                _message = string.Empty;
                if (_nextStep) _nextStep.ClearMechanism();
            }
            Render();
        }
        public void SetSelection(AbilityKind selected, MagneticPolarity sign)
        { _selected = selected; _sign = sign; Render(); }
        public void SetState(MagnetismState state)
        {
            if (state.Positive == 0 && state.Negative == 0) _message = string.Empty;
            _state = state;
            if (_available && _nextStep) _nextStep.SetMechanism(state);
            Render();
        }
        public void ShowResult(MagneticReason reason) { _message = Message(reason); Render(); }
        private bool _insufficientEnergy;
        public void SetEnergy(float energy, float cost) { _insufficientEnergy = energy + 1e-6f < cost; Render(); }
        public void ClearEnergy() { _insufficientEnergy = false; Render(); }
        private void Render()
        {
            if (!_text) return;
            _text.text = _locked.Length > 0 ? "3/4 Magnetismo · " + _locked : !_available ? string.Empty
                : (_selected == AbilityKind.Magnetism ? "MAGNETISMO " + Sign(_sign) : "3/4 Magnetismo")
                    + "    + " + _state.Positive + "/" + _state.Capacity + "    − " + _state.Negative + "/" + _state.Capacity
                    + (_insufficientEnergy ? " · Energía insuficiente" : string.Empty)
                    + (_state.AccessEnabled ? "    ACCESO HABILITADO · COMPUERTA ABIERTA"
                        : _state.MechanismActive ? "    ANCLAJE UNIDO · COMPUERTA ABIERTA" : "    Anclaje libre")
                    + (_state.RecoveryPending ? " · Despeja las posiciones iniciales para recuperar las cajas" : string.Empty)
                    + (_state.GateClosePending ? " · Cierre pendiente: despeja la compuerta" : string.Empty)
                    + "\n3: +   4: −   clic: cargar   clic derecho: retirar   Retroceso: reiniciar"
                    + (_state.CaptureNeedsWind ? "\n" + Message(MagneticReason.CaptureRequiresWind) : string.Empty)
                    + (_message.Length > 0 ? "\n" + _message : string.Empty);
        }
        public static string Sign(MagneticPolarity sign) => sign == MagneticPolarity.Positive ? "+"
            : sign == MagneticPolarity.Negative ? "−" : "○";
        public static string Message(MagneticReason reason)
        {
            switch (reason)
            {
                case MagneticReason.ChargeLimit: return "Límite de cargas del equipo: retira una de ese signo";
                case MagneticReason.InsufficientResource: return "Energía insuficiente";
                case MagneticReason.AlreadyCharged: return "Ya tiene ese signo; clic derecho para retirar";
                case MagneticReason.AdhesionImmune: return "Centinela inmune temporalmente a la adhesión";
                case MagneticReason.NotCharged: return "El objeto no tiene carga";
                case MagneticReason.NoTarget: return "Sin objetivo";
                case MagneticReason.Blocked: return "Bloqueado por geometría";
                case MagneticReason.OutOfRange: return "Fuera de alcance";
                case MagneticReason.NotMetal: return "No es metal manipulable";
                case MagneticReason.Unavailable: return "Magnetismo no disponible en esta escena";
                case MagneticReason.ResetInProgress: return "Magnetismo reiniciado por el equipo; repite el disparo";
                case MagneticReason.CaptureRequiresWind: return "Impulsa la pieza con Viento";
                default: return string.Empty;
            }
        }
        private void OnDisable() { if (_text) _text.text = string.Empty; }
    }
}
