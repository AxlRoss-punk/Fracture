using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Physics
{
    [DisallowMultipleComponent]
    public sealed class EnvironmentalTrapSceneConfig : MonoBehaviour
    {
        public const int Capacity = 2;
        [SerializeField] private EnvironmentalTrap[] _traps = Array.Empty<EnvironmentalTrap>();
        public EnvironmentalTrap[] Capture(LevelId level)
        {
            if (!isActiveAndEnabled || _traps == null || _traps.Length != (level == LevelId.N1 ? 2 : 0))
                throw new ArgumentException("N1 necesita dos trampas D-058; N2/N3 no usan trampas.");
            for (int i = 0; i < _traps.Length; ++i)
            {
                if (!_traps[i] || !_traps[i].isActiveAndEnabled || !_traps[i].IsConfigured) throw new ArgumentException("Trampa D-058 incompleta.");
                for (int j = 0; j < i; ++j) if (_traps[i].ActionTargetId == _traps[j].ActionTargetId || _traps[i].WeightTemplate == _traps[j].WeightTemplate)
                    throw new ArgumentException("Las trampas necesitan identidades y pesos distintos.");
            }
            return (EnvironmentalTrap[])_traps.Clone();
        }
        public static EnvironmentalTrap[] CaptureFor(Scene scene, LevelId level)
        {
            EnvironmentalTrapSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var config in root.GetComponentsInChildren<EnvironmentalTrapSceneConfig>(true))
            { if (found) throw new ArgumentException("Más de un catálogo de trampas."); found = config; }
            if (!found && level != LevelId.N1) return Array.Empty<EnvironmentalTrap>();
            return found ? found.Capture(level) : throw new ArgumentException("Faltan las trampas de N1.");
        }
    }
}
