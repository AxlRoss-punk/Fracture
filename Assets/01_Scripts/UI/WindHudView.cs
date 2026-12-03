using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    [DisallowMultipleComponent]
    public sealed class WindHudView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        private readonly WindPresentation _presentation = new WindPresentation();
        private string _locked = string.Empty;
        private bool _bossPermissions;
        public void SetBossPermissions(AbilityPermissionSnapshot state)
        { _bossPermissions = true; _locked = BossProgressionPresentation.LockedText(state, AbilityKind.Wind); Render(); }
        public void SetDevice(DeviceAssemblySnapshot state)
        { if (!_bossPermissions) { _locked = DevicePresentation.LockedText(state, AbilityKind.Wind); Render(); } }
        public void SetAvailable(bool available, string selectionLabel = "")
        {
            _presentation.Available = available; _presentation.SelectionLabel = selectionLabel;
            _presentation.Result = WindReason.Duplicate; Render();
        }
        public void SetSelection(AbilityKind kind) { _presentation.Selected = kind; Render(); }
        public void SetState(WindPlayerSnapshot state) { _presentation.State = state; Render(); }
        public void ShowResult(WindReason reason) { _presentation.Result = reason; Render(); }
        public void SetEnergy(float energy, float cost) { _presentation.InsufficientEnergy = energy + 1e-6f < cost; Render(); }
        public void ClearEnergy() { _presentation.InsufficientEnergy = false; Render(); }
        private void Render() { if (_text) _text.text = _locked.Length > 0 ? "5 Viento · " + _locked : _presentation.Text; }
        private void OnDisable() { if (_text) _text.text = string.Empty; }
    }
}
