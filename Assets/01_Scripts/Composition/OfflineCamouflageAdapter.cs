using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Autoridad Offline de B7: muestrea pies y movimiento reales del jugador y publica el efecto por objetivo.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineCamouflageAdapter : MonoBehaviour
    {
        [SerializeField] private CamouflageView _hud;
        private CamouflageSceneConfig _config;
        private CamouflageSettings _settings;
        private bool _resolved, _hasLast;
        private Vector3 _last;
        public CamouflageState State { get; private set; }
        public bool Active => _config;

        /// <summary>Llamar una vez por paso, después del motor y antes de la percepción de los Centinelas.</summary>
        public void Sample(in PlayerInputFrame input, in SimulationStep step, bool canAct, CampaignFeatureProfile profile,
            Transform player, SentinelController[] sentinels)
        {
            if (!_resolved)
            {
                _resolved = true;
                if (profile == null) return;
                _config = CamouflageSceneConfig.ResolveFor(gameObject.scene, profile);
                if (!_config) return;
                if (!_hud || !_hud.IsConfigured) throw new System.ArgumentException("B7 requiere el HUD de camuflaje.");
                _settings = _config.Settings;
            }
            if (!_config || !player) return;
            Vector3 feet = player.position, delta = _hasLast ? feet - _last : Vector3.zero;
            delta.y = 0f; _last = feet; _hasLast = true;
            float speed = step.DeltaTime > 0f ? delta.magnitude / step.DeltaTime : 0f;
            bool moving = input.Move.sqrMagnitude > 0.0001f;
            var sample = new CamouflageSample(canAct && _config.Contains(feet), speed, input.SprintHeld && moving,
                canAct && (input.AbilityPressed || input.GrenadeThrowPressed));
            State = CamouflageRules.Step(_settings, State, sample, step.DeltaTime);
            var effect = CamouflageRules.EffectFor(_settings, State.Status);
            if (sentinels != null) foreach (var sentinel in sentinels) if (sentinel) sentinel.SetTargetCamouflage(player, effect);
            _hud.Present(State.Status);
        }

        /// <summary>Reaparición o restauración: sin arrastre de tiempo ni de velocidad.</summary>
        public void ResetState() { State = new CamouflageState(CamouflageStatus.Outside, 0, 0, checked(State.Revision + 1)); _hasLast = false; if (_hud) _hud.Present(CamouflageStatus.Outside); }
    }
}
