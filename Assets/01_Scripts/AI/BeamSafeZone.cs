using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.AI
{
    [DisallowMultipleComponent]
    public sealed class BeamSafeZone : MonoBehaviour
    {
        [SerializeField, Tooltip("AABB en coordenadas mundiales. No depende del Transform ni necesita collider. Estática durante la misión.")]
        private Bounds _worldBounds = new Bounds(Vector3.zero, Vector3.one);

        /// <summary>Captura por escena al comenzar la simulación; varias zonas forman una unión.</summary>
        public static BeamSafeZoneRules Resolve(Scene scene)
        {
            var bounds = new List<Bounds>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var zone in root.GetComponentsInChildren<BeamSafeZone>(true))
                    if (zone.isActiveAndEnabled) bounds.Add(zone._worldBounds);
            return bounds.Count == 0 ? BeamSafeZoneRules.Empty : new BeamSafeZoneRules(bounds.ToArray());
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(_worldBounds.center, _worldBounds.size);
        }
    }
}
