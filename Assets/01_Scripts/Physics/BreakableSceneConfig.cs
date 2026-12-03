using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using EntityId = Fracture.Contracts.EntityId;
namespace Fracture.Physics
{
    /// <summary>Enlaza por ID del catálogo, sin introducir dependencia de Gameplay ni depender del orden del Inspector.</summary>
    [DisallowMultipleComponent]
    public sealed class BreakableSceneConfig : MonoBehaviour
    {
        [SerializeField] private BreakableProp[] _props = Array.Empty<BreakableProp>();
        public static BreakableProp[] CaptureFor(Scene scene, EntityId[] ids)
        {
            int count = ids.Length;
            BreakableSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var config in root.GetComponentsInChildren<BreakableSceneConfig>(true))
            { if (found || !config.isActiveAndEnabled) throw new ArgumentException("Catálogo de frágiles repetido/inactivo."); found = config; }
            if (!found || found._props == null || found._props.Length != count) throw new ArgumentException("Censo de frágiles incompleto.");
            for (int i = 0; i < count; ++i)
            {
                var prop = found._props[i];
                if (!prop || !prop.isActiveAndEnabled || prop.gameObject.scene != scene || !prop.IsConfigured) throw new ArgumentException("Frágil sin configurar.");
                for (int j = 0; j < i; ++j) if (found._props[j] == prop) throw new ArgumentException("Frágil repetido.");
            }
            var sorted = new BreakableProp[count];
            for (int i = 0; i < count; ++i)
            {
                foreach (var prop in found._props) if (prop.CatalogId == ids[i])
                { if (sorted[i]) throw new ArgumentException("ID de frágil repetido."); sorted[i] = prop; }
                if (!sorted[i]) throw new ArgumentException("Falta un frágil del catálogo.");
            }
            return sorted;
        }
    }
}
