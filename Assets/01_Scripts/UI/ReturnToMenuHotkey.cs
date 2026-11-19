using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Fracture.UI
{
    /// <summary>
    /// F10 vuelve al menú principal (F4-01). Provisional hasta el menú de pausa: no usa Esc, que libera el cursor.
    /// </summary>
    public sealed class ReturnToMenuHotkey : MonoBehaviour
    {
        [SerializeField] private string _menuScene = "Menu_Principal";

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f10Key.wasPressedThisFrame)
            {
                Fracture.Contracts.CampaignLaunch.Clear();
                SceneManager.LoadScene(_menuScene);
            }
        }
    }
}
