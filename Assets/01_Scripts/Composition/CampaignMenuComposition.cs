using Fracture.Missions;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Enlaza Missions con UI sin introducir una referencia de UI a Missions.</summary>
    [DefaultExecutionOrder(-300), DisallowMultipleComponent]
    public sealed class CampaignMenuComposition : MonoBehaviour
    {
        [SerializeField] private CampaignData _campaignData;
        [SerializeField] private MainMenuController _menu;
        [Tooltip("Vacío usa producción; para QA usar fracture.qa.campaign.<caso>.")]
        [SerializeField] private string _qaProgressKey;

        private void Awake()
        {
            if (!_campaignData) return;
            if (!_menu || !_campaignData.IsValid)
            { Debug.LogError("CampaignMenuComposition requiere menú y catálogo de campaña válidos.", this); return; }
            // MainMenuController informa el parseo inválido; nunca leer producción en ese caso.
            if (Fracture.Contracts.CampaignQaCommandLine.Current.Error != null) return;
            var store = CampaignProgressStore.ForCampaign(_qaProgressKey);
            var progress = new CampaignProgress(_campaignData, store);
            _menu.ConfigureCampaign(_campaignData, progress.HighestReached, progress.HasProgress, progress.Message);
        }
    }
}
