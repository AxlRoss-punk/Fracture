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
        private PlayerShieldSnapshot _shield;
        public void PresentShield(PlayerShieldSnapshot snapshot) { _shield = snapshot; Refresh(); }
        public string Text => _text ? _text.text : "";
        // D-065: lectura para la barra de vida (solo presentación).
        public PlayerHealthHudSnapshot Snapshot => _snapshot;
        public PlayerShieldSnapshot Shield => _shield;
        public event Action Changed;
        /// <summary>D-065: con la barra de VIDA visible, el texto omite salud, escudo y vidas (ya dibujados).</summary>
        public bool Compact { get => _compact; set { _compact = value; Refresh(); } }
        private bool _compact;
        private string _hintColor;
        /// <summary>D-065: color de las líneas de ayuda (Q/R) en modo compacto.</summary>
        public void SetHintColor(Color color) { _hintColor = "#" + ColorUtility.ToHtmlStringRGBA(color); Refresh(); }
        public bool IsConfigured => _text && _text.isActiveAndEnabled && _text.gameObject.scene == gameObject.scene;
        public void Bind(Func<double> now) { _now = now; }
        public void Present(PlayerHealthHudSnapshot snapshot) { CueDamage(_snapshot, snapshot); _snapshot = snapshot; Refresh(); }
        /// <summary>D-069b: sonido de daño cuando baja la salud del mismo jugador en juego. El derribo tiene el suyo
        /// y el primer snapshot o un cambio de jugador no suenan. Vista compartida: igual en 1P y en 2P.</summary>
        public static bool IsDamage(in PlayerHealthHudSnapshot previous, in PlayerHealthHudSnapshot next)
            => previous.Personal.Player.IsValid && previous.Personal.Player == next.Personal.Player
               && previous.Phase == CampaignRecoveryPhase.Playing && next.Phase == CampaignRecoveryPhase.Playing
               && !next.Downed && !previous.Downed
               && next.Personal.Health < previous.Personal.Health - 0.01f;
        private static void CueDamage(in PlayerHealthHudSnapshot previous, in PlayerHealthHudSnapshot next)
        { if (IsDamage(previous, next)) ProvisionalSounds.Play(SoundCue.Damage); }
        private void Update() { if (_snapshot.Phase == CampaignRecoveryPhase.GameOver) Refresh(); }
        private void Refresh()
        {
            Changed?.Invoke(); PresentGameOver();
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
            string shield = !_shield.Available ? "" : " | Escudo " + (_shield.Charges > 0 ? "[|]" : "[ ]")
                + (_shield.Charges > 1 ? "[|]" : "[ ]") + (_shield.Charges > 2 ? "[|]" : "[ ]")
                + (_shield.Active ? " ALZADO" : _shield.Charges == 0 ? " ROTO" : "");
            string head = _compact ? "" : "Salud " + _snapshot.Personal.Health.ToString("0") + "/" + _snapshot.Personal.Maximum.ToString("0") + own
                + shield + " | Vidas del equipo: " + _snapshot.Lives;
            string info = mate + damage + recovery;
            string hints = (_shield.Available ? "\nMantén Q: escudo contra el rayo" : "")
                + (_snapshot.Phase == CampaignRecoveryPhase.Playing ? "\nR 4 s — reiniciar nivel; consume una vida del equipo" : "");
            if (!_compact) { _text.text = head + info + hints; return; }
            info = info.TrimStart('\n');
            if (info.Length == 0) hints = hints.TrimStart('\n');
            // D-065: solo las ayudas de teclas en gris; daño, derribo y GAME OVER conservan el color del texto.
            if (_hintColor != null && hints.Length != 0) hints = "<color=" + _hintColor + ">" + hints + "</color>";
            _text.text = info + hints;
        }
        private static string Cause(PlayerDamageCause cause) => cause == PlayerDamageCause.Sentinel ? "captura de Centinela"
            : cause == PlayerDamageCause.Beam ? "rayo de Centinela"
            : cause == PlayerDamageCause.Contact ? "peligro de contacto" : "vacío / fuera del volumen jugable";
        private GameOverOverlay _gameOver;
        public GameOverOverlay GameOver => _gameOver;
        /// <summary>D-067 A1: velo con «GAME OVER» grande y centrado mientras dura la fase.</summary>
        private void PresentGameOver()
        {
            if (_snapshot.Phase != CampaignRecoveryPhase.GameOver) { if (_gameOver) _gameOver.Hide(); return; }
            if (!_gameOver) _gameOver = GameOverOverlay.Create(transform);
            _gameOver.Show(_snapshot.Until > 0 ? "Nueva N1 con 3 vidas en "
                + Math.Max(0, Math.Ceiling(_snapshot.Until - (_now?.Invoke() ?? 0))).ToString("0") + " s" : "Preparando guardado de nueva N1…");
        }
        // D-067d: el velo es un lienzo raíz aparte; muere con esta vista.
        private void OnDestroy()
        {
            if (!_gameOver) return;
            if (Application.isPlaying) Destroy(_gameOver.gameObject); else DestroyImmediate(_gameOver.gameObject);
        }
        public void Clear() { _snapshot = default; _shield = default; _now = null; if (_text) _text.text = ""; if (_gameOver) _gameOver.Hide(); Changed?.Invoke(); }
    }
}
