using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    /// <summary>Disponibilidad explícita por escena; debe vivir fuera de las composiciones.</summary>
    [DisallowMultipleComponent]
    public sealed class WindSceneConfig : MonoBehaviour
    {
        [SerializeField] private WindData _data;
        [SerializeField] private WindBody[] _offlineBodies = new WindBody[0];
        [Tooltip("Incluir todos los sólidos que ocluyen, también paredes y cajas.")]
        [SerializeField] private LayerMask _rayLayers = ~0;
        public WindData Data => _data;
        public int RayLayers => _rayLayers.value;
        public WindBody[] OfflineBodies => _offlineBodies == null ? System.Array.Empty<WindBody>() : (WindBody[])_offlineBodies.Clone();
        public bool IsConfigured => isActiveAndEnabled && _data && _data.IsValid && _rayLayers.value != 0 && ValidCatalog();
        private bool ValidCatalog()
        {
            if (_offlineBodies == null) return false;
            var seen = new System.Collections.Generic.HashSet<WindBody>();
            foreach (var body in _offlineBodies)
                if (!body || body.gameObject.scene != gameObject.scene || !seen.Add(body)) return false;
            return true;
        }
        public static WindSceneConfig FindFor(Scene scene)
        {
            WindSceneConfig found = null;
            foreach (var config in FindObjectsByType<WindSceneConfig>())
            {
                if (config.gameObject.scene != scene || !config.isActiveAndEnabled) continue;
                // Incluso una segunda configuración inválida es ambigua: falla cerrada.
                if (found || !config.IsConfigured) return null;
                found = config;
            }
            return found;
        }
    }
}
