using UnityEngine;

namespace Fracture.Physics
{
    [CreateAssetMenu(menuName = "Fracture/Wind Data")]
    public sealed class WindData : ScriptableObject
    {
        // Hipótesis V-R1..V-R5 pendientes de aprobación y de pruebas de balance.
        [SerializeField] private float _range = 10f;
        [SerializeField] private float _maxMass = 80f;
        [SerializeField] private float _force = 120f;
        [SerializeField] private float _duration = 3f;
        [SerializeField] private float _cooldown = 4f;
        [SerializeField] private float _maxForce = 240f;
        [SerializeField] private float _maxHorizontalSpeed = 6f;
        [SerializeField] private int _currentsPerPlayer = 1;
        [SerializeField] private int _teamCapacity = 2;
        [Tooltip("Ruta de botón del Input System; el adaptador la valida sin modificar el mapa Player.")]
        [SerializeField] private string _selectionBinding = "<Keyboard>/5";
        public WindSettings Settings => new WindSettings(_range, _maxMass, _force, _duration, _cooldown,
            _maxForce, _maxHorizontalSpeed, _currentsPerPlayer, _teamCapacity, _selectionBinding);
        public bool IsValid
        {
            get { try { _ = Settings; return true; } catch (System.ArgumentException) { return false; } }
        }
    }
}
