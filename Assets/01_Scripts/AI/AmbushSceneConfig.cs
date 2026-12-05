using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.AI
{
    /// <summary>
    /// D-062: ranuras de emboscada de la escena. Cada ranura liga un Centinela de escena (en Fusion, la plantilla cuyo
    /// EntityId identifica al actor de red) con el objeto de la parte (su WeaponPartPickup). Los adaptadores leen el id
    /// de la parte del propio pickup, así que no hay un id duplicado que pueda desincronizarse.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AmbushSceneConfig : MonoBehaviour
    {
        [Serializable]
        public struct Slot
        {
            [Tooltip("Centinela dormido de la emboscada (sin rayo, no jefe).")] public SentinelController Sentinel;
            [Tooltip("Objeto con el WeaponPartPickup cuya recogida lo despierta; su posición es el origen del pulso.")] public Transform Part;
        }

        [SerializeField] private Slot[] _slots = Array.Empty<Slot>();

        /// <summary>Valida y copia. Un Centinela solo puede estar en una ranura; una parte puede tener varios robots.</summary>
        public Slot[] CaptureSlots()
        {
            if (_slots == null) throw new ArgumentException("Emboscada sin ranuras.");
            var sentinels = new HashSet<SentinelController>();
            foreach (var slot in _slots)
            {
                if (!slot.Sentinel || !slot.Part || slot.Sentinel.gameObject.scene != gameObject.scene
                    || slot.Part.gameObject.scene != gameObject.scene || !sentinels.Add(slot.Sentinel))
                    throw new ArgumentException("Ranura de emboscada incompleta, de otra escena o con Centinela repetido.");
                var data = slot.Sentinel.Data;
                if (!data || data.Kind == SentinelKind.Guardian || data.BeamSettings.Enabled)
                    throw new ArgumentException("El Centinela de emboscada necesita un perfil regular sin rayo.");
            }
            return (Slot[])_slots.Clone();
        }

        public static AmbushSceneConfig FindFor(Scene scene)
        {
            AmbushSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var config in root.GetComponentsInChildren<AmbushSceneConfig>(true))
            {
                if (!config.isActiveAndEnabled) continue; // Desactivar el componente apaga la emboscada sin tocar el resto.
                if (found) throw new ArgumentException("Se requiere una sola configuración de emboscada activa.");
                found = config;
            }
            return found;
        }
    }
}
