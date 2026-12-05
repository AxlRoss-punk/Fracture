using Fracture.Contracts;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    [DisallowMultipleComponent]
    public sealed class OfflineHealthPresenter : MonoBehaviour
    {
        [SerializeField] private PlayerHealthView _view;
        [SerializeField] private HudPresenter _presenter;
        private OfflineSimulationDriver _driver;
        public void Initialize(OfflineSimulationDriver driver)
        {
            if (!_view || !_view.isActiveAndEnabled || !_view.IsConfigured || !_presenter)
                throw new System.ArgumentException("Health requiere una vista con TMP activo y HudPresenter.");
            _driver = driver; _view.Bind(() => driver.SimulationTime);
            _presenter.SetHealthMode(true);
            driver.Health.Changed += OnHealth;
            if (driver.Shield != null) driver.Shield.Changed += OnShield;
            driver.Life.SnapshotChanged += OnLife;
            driver.Saves.RecoveryChanged += Present;
            Present();
        }
        private void OnHealth(PlayerHealthSnapshot snapshot) => Present();
        private void OnShield(PlayerShieldSnapshot snapshot) => _view.PresentShield(snapshot);
        private void OnLife(PlayerLifeSnapshot snapshot) => Present();
        private void Present()
        {
            var saves = _driver.Saves;
            _view.PresentShield(_driver.Shield?.Snapshot ?? default);
            _view.Present(new PlayerHealthHudSnapshot(_driver.Health.Snapshot, _driver.Life.State == PlayerLifeState.Downed,
                default, false, saves.Session.Run.Lives, saves.Session.Run.Recovery, saves.RecoveryCause, saves.RecoveryLevel,
                saves.RecoveryUntil, saves.HealthRecovery?.WriteFailed ?? false, saves.RecoveryDestination));
        }
        private void OnDestroy()
        {
            if (_driver)
            {
                if (_driver.Health != null) _driver.Health.Changed -= OnHealth;
                if (_driver.Shield != null) _driver.Shield.Changed -= OnShield;
                if (_driver.Life != null) _driver.Life.SnapshotChanged -= OnLife;
                if (_driver.Saves) _driver.Saves.RecoveryChanged -= Present;
            }
            if (_view) _view.Clear();
            if (_presenter) _presenter.SetHealthMode(false);
        }
    }
}
