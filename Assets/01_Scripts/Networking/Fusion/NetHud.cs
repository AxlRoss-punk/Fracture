using Fracture.Contracts;
using Fracture.UI;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// HUD del jugador local en la sala cooperativa (F4-02). Reutiliza el HudPresenter del MVP (habilidades con
    /// recarga, objetivo, estado y R) alimentándolo con el estado replicado, y añade el panel del compañero
    /// (estado y distancia). Solo presenta: no decide nada. -fracture-report registra lo que muestra.
    /// </summary>
    public sealed class NetHud : MonoBehaviour
    {
        [SerializeField] private HudPresenter _presenter;
        [SerializeField] private float _pushCooldown = 0.6f;
        [SerializeField] private float _gravityCooldown = 1.5f;

        private NetPlayer _local;
        private NetworkRunner _runner;
        private bool _bound;
        private TMP_Text _teammate;
        private bool _report;
        private float _nextReport;
        private string _lastTeammate = string.Empty;
        private AbilityKind _selected = (AbilityKind)(-1);

        /// <summary>Texto actual del panel del compañero (para pruebas y registros).</summary>
        public string TeammateText => _teammate != null ? _teammate.text : string.Empty;

        private void Awake()
        {
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            _report |= Application.isEditor;
            BuildTeammatePanel();
        }

        private void BuildTeammatePanel()
        {
            Canvas canvas = _presenter != null ? _presenter.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            var go = new GameObject("Companero", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var background = go.GetComponent<Image>();
            background.color = new Color(0.04f, 0.06f, 0.14f, 0.75f);
            background.raycastTarget = false;
            var rect = background.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-16f, -16f);
            rect.sizeDelta = new Vector2(330f, 74f);
            var textGo = new GameObject("Texto", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            _teammate = textGo.GetComponent<TextMeshProUGUI>();
            _teammate.fontSize = 22;
            _teammate.alignment = TextAlignmentOptions.Left;
            _teammate.color = Color.white;
            _teammate.raycastTarget = false;
            var textRect = _teammate.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            go.SetActive(false);
        }

        private double Now => _runner != null ? (double)_runner.Tick.Raw * _runner.DeltaTime : 0d;

        private void Update()
        {
            if (_presenter == null) return;
            if (_local == null || _local.Object == null || !_local.Object.IsValid)
            {
                _local = null;
                foreach (NetPlayer player in NetPlayer.All)
                    if (player != null && player.Object != null && player.Object.IsValid && player.HasInputAuthority) { _local = player; break; }
                if (_local == null)
                {
                    if (_bound) { _presenter.Unbind(); _bound = false; if (_teammate != null) _teammate.transform.parent.gameObject.SetActive(false); }
                    return;
                }
                _runner = _local.Runner;
            }
            if (!_bound)
            {
                _presenter.Bind(() => Now, _pushCooldown, _gravityCooldown);
                _bound = true;
                _selected = (AbilityKind)(-1);
                if (_teammate != null) _teammate.transform.parent.gameObject.SetActive(true);
            }

            var id = new PlayerId(checked((ulong)_local.Object.InputAuthority.PlayerId));
            double now = Now;

            // Habilidad seleccionada y recargas (replicadas por el host)
            AbilityKind selected = PlayerSyncCallbacks.LocalSelectedAbility;
            if (selected != _selected) { _selected = selected; _presenter.SetSelected(selected); }
            NetAbilities abilities = _local.GetComponent<NetAbilities>();
            NetLife life = _local.GetComponent<NetLife>();
            bool active = life == null || !life.IsDowned;
            if (abilities != null)
            {
                _presenter.SetState(new AbilityState(id, AbilityKind.Push, abilities.PushReadyTick * (double)_runner.DeltaTime, 1, active));
                _presenter.SetState(new AbilityState(id, AbilityKind.Gravity, abilities.GravityReadyTick * (double)_runner.DeltaTime, 1, active));
            }

            // Estado del jugador y R
            if (life != null)
            {
                _presenter.SetLife(new PlayerLifeSnapshot(id, life.State, 1, life.IsDowned ? now + 1.5 : 0d, 0d, false));
                _presenter.SetRetry(new RetrySnapshot(life.RetryHeldSeconds > 0.01f, false, life.RetryHeldSeconds, 1.5f, 4f));
            }

            // Misión replicada
            NetMissionState mission = FindFirstObjectByType<NetMissionState>();
            NetMissionWorld world = NetMissionWorld.Instance;
            if (mission != null && world != null && world.TryGetObjectiveIds(out ObjectiveId idFirst, out ObjectiveId idSecond))
                _presenter.SetMission(new MissionSnapshot(
                    new ObjectiveSnapshot(idFirst, mission.FirstActivated, mission.FirstProgress),
                    new ObjectiveSnapshot(idSecond, mission.SecondActivated, mission.SecondProgress),
                    mission.Revision, mission.Completed, now));

            UpdateTeammate(life);
        }

        private void UpdateTeammate(NetLife ownLife)
        {
            if (_teammate == null) return;
            NetPlayer mate = null;
            foreach (NetPlayer player in NetPlayer.All) if (player != null && player != _local && player.Object != null && player.Object.IsValid) { mate = player; break; }
            string text;
            if (mate == null) text = "Compañero: esperando…";
            else
            {
                NetLife mateLife = mate.GetComponent<NetLife>();
                float distance = Vector3.Distance(_local.transform.position, mate.transform.position);
                string state = mateLife != null && mateLife.IsDowned ? "DERRIBADO" : "activo";
                text = "Compañero (jugador " + mate.Object.InputAuthority.PlayerId + ")\n" + state + " · " + distance.ToString("F0") + " m"
                    + (mateLife != null && mateLife.RetryHeldSeconds > 0.01f ? " · mantiene R " + mateLife.RetryHeldSeconds.ToString("F1") + " s" : string.Empty);
            }
            _teammate.text = text;
            _teammate.color = mate != null && mate.GetComponent<NetLife>() != null && mate.GetComponent<NetLife>().IsDowned ? new Color(1f, 0.5f, 0.3f) : Color.white;
            if (_report && text != _lastTeammate && Time.unscaledTime >= _nextReport)
            {
                _nextReport = Time.unscaledTime + 1f;
                _lastTeammate = text;
                Debug.Log("[HUD] " + (_local.HasStateAuthority ? "host" : "cliente") + " panel compañero: " + text.Replace("\n", " | "));
            }
        }
    }
}
