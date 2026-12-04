using Fracture.Contracts;
using UnityEngine;

namespace Fracture.UI
{
    /// <summary>B7: «Camuflado» o «Expuesto» dentro de un escondite; nunca afirma invisibilidad.</summary>
    [DisallowMultipleComponent]
    public sealed class CamouflageView : MonoBehaviour
    {
        [SerializeField] private TMPro.TMP_Text _text;
        public bool IsConfigured => isActiveAndEnabled && _text;
        public static string Label(CamouflageStatus status) => status == CamouflageStatus.Camouflaged ? "Camuflado"
            : status == CamouflageStatus.Exposed ? "Expuesto" : string.Empty;
        public void Present(CamouflageStatus status)
        { string label = Label(status); if (_text && _text.text != label) _text.text = label; }
    }
}
