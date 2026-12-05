using System;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PlayerShieldSceneConfig : MonoBehaviour
    {
        [SerializeField] private bool _available;
        [SerializeField] private LevelId _level = LevelId.N1;
        [SerializeField] private PlayerShieldData _data;
        public bool Available => isActiveAndEnabled && _available
            && (_level == LevelId.N1 || _level == LevelId.N2 || _level == LevelId.N3);
        public PlayerShieldRules CreateRules() => Available
            ? new PlayerShieldRules(_data ? _data.Capture() : throw new ArgumentException("Falta PlayerShieldData."), true) : null;
        public static PlayerShieldRules Resolve(Scene scene)
        {
            PlayerShieldSceneConfig found = null;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var config in root.GetComponentsInChildren<PlayerShieldSceneConfig>(true))
                {
                    if (found) throw new ArgumentException("Dos configuraciones de escudo en la escena.");
                    found = config;
                }
            return found ? found.CreateRules() : null;
        }
    }
}
