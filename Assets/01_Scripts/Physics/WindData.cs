using UnityEngine;

namespace Fracture.Physics
{
    [CreateAssetMenu(menuName = "Fracture/Wind Data")]
    public sealed class WindData : ScriptableObject
    {
        // D-044 / V-R4 revisada: aceleración en m/s². No renombrar con FormerlySerializedAs:
        // los antiguos 120/240 N requieren una migración explícita a 8/16 m/s² en los assets.
        [SerializeField] private float _range = 10f;
        [SerializeField] private float _maxMass = 80f;
        [Tooltip("Aceleración horizontal por corriente (m/s²), independiente de la masa permitida.")]
        [SerializeField] private float _acceleration = 8f;
        [SerializeField] private float _duration = 3f;
        [SerializeField] private float _cooldown = 4f;
        [Tooltip("Magnitud máxima de la suma de aceleraciones de viento por pieza (m/s²).")]
        [SerializeField] private float _maxAcceleration = 16f;
        [SerializeField] private float _maxHorizontalSpeed = 6f;
        [SerializeField] private int _currentsPerPlayer = 1;
        [SerializeField] private int _teamCapacity = 2;
        [Tooltip("Ruta de botón del Input System; el adaptador la valida sin modificar el mapa Player.")]
        [SerializeField] private string _selectionBinding = "<Keyboard>/5";
        public WindSettings Settings => new WindSettings(_range, _maxMass, _acceleration, _duration, _cooldown,
            _maxAcceleration, _maxHorizontalSpeed, _currentsPerPlayer, _teamCapacity, _selectionBinding);
        public bool IsValid
        {
            get { try { _ = Settings; return true; } catch (System.ArgumentException) { return false; } }
        }
    }
}
