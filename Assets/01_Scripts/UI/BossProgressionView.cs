using Fracture.Contracts;
using TMPro;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class BossProgressionView : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour _source;
        [SerializeField] private HudPresenter _hud;
        [SerializeField] private MagnetismHudView _magnetism;
        [SerializeField] private WindHudView _wind;
        [SerializeField] private TMP_Text _notice;
        private IBossProgressionSource _progression;
        private readonly BossGrantMessageCursor _cursor = new BossGrantMessageCursor();
        private float _until;
        private void OnEnable()
        {
            _cursor.Clear(); _progression = _source as IBossProgressionSource;
            if (_progression == null) return;
            _progression.ProgressionChanged += OnProgression;
            _progression.PermissionsChanged += OnPermissions;
            OnPermissions(_progression.Permissions); OnProgression(_progression.Progression);
        }
        private void OnPermissions(AbilityPermissionSnapshot permissions)
        {
            if (_progression == null || _progression.Progression.RunId == 0) return;
            if (_hud) _hud.SetBossPermissions(permissions);
            if (_magnetism) _magnetism.SetBossPermissions(permissions);
            if (_wind) _wind.SetBossPermissions(permissions);
        }
        private void OnProgression(BossProgressionSnapshot snapshot)
        {
            string message = _cursor.Observe(snapshot);
            if (_notice && message.Length != 0) { _notice.text = message; _until = Time.unscaledTime + 3f; }
        }
        private void Update() { if (_notice && Time.unscaledTime >= _until) _notice.text = ""; }
        private void OnDisable()
        {
            if (_progression != null) { _progression.ProgressionChanged -= OnProgression; _progression.PermissionsChanged -= OnPermissions; }
            _progression = null; _cursor.Clear(); if (_notice) _notice.text = "";
        }
    }
}
