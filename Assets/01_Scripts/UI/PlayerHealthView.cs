using System;
using Fracture.Contracts;
using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>Presentación por eventos; el reloj solo anima el aviso, no consulta sistemas de juego.</summary>
    public sealed class PlayerHealthView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        private PlayerHealthHudSnapshot _snapshot;
        private Func<double> _now;
        public string Text => _text ? _text.text : "";
        public bool IsConfigured => _text && _text.isActiveAndEnabled && _text.gameObject.scene == gameObject.scene;
        public void Bind(Func<double> now) { _now = now; }
        public void Present(PlayerHealthHudSnapshot snapshot) { _snapshot = snapshot; Refresh(); }
        private void Update() { if (_snapshot.Phase == CampaignRecoveryPhase.GameOver) Refresh(); }
        private void Refresh()
        {
            if (!_text || !_snapshot.Personal.Player.IsValid) return;
            string own = _snapshot.Downed ? " — DERRIBADO" : "";
            string mate = !_snapshot.Companion.Player.IsValid ? "" : "\nCompañero: " + _snapshot.Companion.Health.ToString("0")
                + "/" + _snapshot.Companion.Maximum.ToString("0") + (_snapshot.CompanionDowned ? " — DERRIBADO" : "");
            string damage = _snapshot.Personal.Cause == PlayerDamageCause.None ? "" : "\nDaño: " + Cause(_snapshot.Personal.Cause);
            string recovery = _snapshot.Phase == CampaignRecoveryPhase.Playing ? "" : _snapshot.Phase == CampaignRecoveryPhase.GameOver
                ? _snapshot.Until > 0 ? "\nGAME OVER — nueva N1, 3 vidas en "
                    + Math.Max(0, Math.Ceiling(_snapshot.Until - (_now?.Invoke() ?? 0))).ToString("0") + " s"
                    : "\nPreparando guardado de nueva N1…"
                : "\nRetroceso a " + (string.IsNullOrEmpty(_snapshot.DestinationName) ? _snapshot.Destination.ToString() : _snapshot.DestinationName)
                    + (_snapshot.Cause == CampaignRecoveryCause.LevelRestart ? " — entrada al nivel" : " — última estación");
            if (_snapshot.WriteFailed) recovery += "\nNo se pudo guardar. Recuperación bloqueada; F10: menú.";
            _text.text = "Salud " + _snapshot.Personal.Health.ToString("0") + "/" + _snapshot.Personal.Maximum.ToString("0") + own
                + " | Vidas del equipo: " + _snapshot.Lives + mate + damage + recovery
                + (_snapshot.Phase == CampaignRecoveryPhase.Playing ? "\nR 4 s — reiniciar nivel; consume una vida del equipo" : "");
        }
        private static string Cause(PlayerDamageCause cause) => cause == PlayerDamageCause.Sentinel ? "captura de Centinela"
            : cause == PlayerDamageCause.Contact ? "peligro de contacto" : "vacío / fuera del volumen jugable";
        public void Clear() { _snapshot = default; _now = null; if (_text) _text.text = ""; }
    }
}
