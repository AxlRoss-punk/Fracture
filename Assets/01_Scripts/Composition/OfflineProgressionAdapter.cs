using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using UnityEngine;

namespace Fracture.Offline
{
    /// <summary>Conducido por OfflineSimulationDriver; no tiene reloj ni carga escenas.</summary>
    [DisallowMultipleComponent]
    public sealed class OfflineProgressionAdapter : MonoBehaviour, IBaseShotFeedbackSource
    {
        private static BossProgressionCarry _carry = new BossProgressionCarry();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCarry() => _carry = new BossProgressionCarry();
        private OfflineSimulationDriver _driver;
        private BossUnlockSceneConfig _config;
        private BossUnlockEntry[] _catalog;
        private EnvironmentalTrap[] _traps;
        private readonly Dictionary<SentinelController, Action<SentinelNeutralized>> _subscriptions = new Dictionary<SentinelController, Action<SentinelNeutralized>>();
        private BaseShotService _shot;
        public BossUnlockRules Rules { get; private set; }
        public event Action<BaseShotResult, Vector3> BaseShotResolved;
        public void Initialize(OfflineSimulationDriver driver)
        {
            var scope = driver.Features;
            if (scope == null || !scope.Profile.Uses(CampaignSystems.BossPermissions)) return;
            _driver = driver;
            _config = BossUnlockSceneConfig.FindFor(gameObject.scene);
            var shot = BaseShotSceneConfig.FindFor(gameObject.scene);
            if (!_config || !shot) throw new ArgumentException("Falta configuración B1 de jefes o disparo inicial.");
            _catalog = _config.Capture(); bool found = false;
            foreach (var row in _catalog)
                if (row.Level == _config.Level)
                    foreach (var actor in driver.CaptureSentinels())
                        if (actor && actor.isActiveAndEnabled && actor.Id == row.Actor)
                        {
                            bool guardian = _config.Level == LevelId.N2;
                            if ((actor.Data.Kind == SentinelKind.Guardian) != guardian || (guardian && actor.Data.ActivationPolicy != SentinelActivationPolicy.AtStart))
                                throw new ArgumentException("El jefe D-058 necesita su perfil correcto; el Guardián debe usar AtStart.");
                            found = true;
                        }
            if (!found) throw new ArgumentException("El jefe configurado no está en el catálogo Offline activo.");
            Rules = new BossUnlockRules(_catalog, scope.RunId, scope.WorldEpoch, _carry.Enter(scope.RunId, _config.Level));
            _traps = EnvironmentalTrapSceneConfig.CaptureFor(gameObject.scene, _config.Level);
            _shot = new BaseShotService(scope, driver.Abilities.State.Player, shot.World, shot.Settings);
            _shot.Resolved += OnShot;
            Rules.ProgressionChanged += _carry.Observe;
            _config.Bind(Rules); scope.BindPermissions(Rules);
            scope.WorldInvalidated += OnInvalidated;
            BindWorld();
        }
        private void OnShot(BaseShotResult result, Vector3 origin) => BaseShotResolved?.Invoke(result, origin);
        private void BindWorld()
        {
            var scope = _driver.Features;
            foreach (var sentinel in _driver.CaptureSentinels())
            {
                if (!sentinel || !sentinel.isActiveAndEnabled) continue;
                sentinel.ConfigureCampaignStun(scope.RunId, scope.WorldEpoch);
                ulong run = scope.RunId, epoch = scope.WorldEpoch;
                Action<SentinelNeutralized> handler = evidence => { if (scope.AdmissionOpen) Rules.AcceptNeutralization(_config.Level, evidence, run, epoch); };
                sentinel.Neutralized += handler; _subscriptions.Add(sentinel, handler);
            }
            foreach (var trap in _traps) trap.BindAuthority(scope.RunId, scope.WorldEpoch, trap.WeightTemplate, () => scope.AdmissionOpen);
        }
        private void OnInvalidated(ulong epoch)
        {
            UnbindWorld();
            // B4 aplica una sola foto final antes de reabrir; no publicar una concesión intermedia.
        }
        public void RestoreProgression(byte defeated) // Aplicación de B4 tras la preparación, en la época ya invalidada.
        {
            if (_driver.Features.AdmissionOpen || _driver.Features.WorldEpoch <= Rules.Progression.WorldEpoch)
                throw new InvalidOperationException("Restaurar progresión requiere una época nueva con admisión cerrada.");
            UnbindWorld(); Rules.ProgressionChanged -= _carry.Observe;
            Rules = new BossUnlockRules(_catalog, _driver.Features.RunId, _driver.Features.WorldEpoch, defeated);
            Rules.ProgressionChanged += _carry.Observe; _carry.Observe(Rules.Progression);
            _config.Bind(Rules); _driver.Features.BindPermissions(Rules); BindWorld();
        }
        public void Fire(in PlayerInputFrame input, Vector3 origin, Vector3 forward, in SimulationStep step)
        {
            if (_shot == null || input.SelectedAbility != AbilityKind.BaseShot || !input.AbilityPressed) return;
            var command = new CommandId(_driver.Abilities.State.Player, input.AbilitySequence, _driver.Abilities.Generation);
            _shot.Fire(_driver.Features.Context(command), _driver.Abilities.Generation,
                _driver.Abilities.IsActive, origin, forward, step);
        }
        private void UnbindWorld()
        {
            foreach (var pair in _subscriptions) if (pair.Key) pair.Key.Neutralized -= pair.Value;
            _subscriptions.Clear();
            if (_traps != null) foreach (var trap in _traps) if (trap) trap.ReleaseAuthority();
        }
        private void OnDestroy()
        {
            UnbindWorld();
            if (_driver && _driver.Features != null) _driver.Features.WorldInvalidated -= OnInvalidated;
            if (_config) _config.Bind(null);
            if (Rules != null) Rules.ProgressionChanged -= _carry.Observe;
            if (_shot != null) _shot.Resolved -= OnShot;
        }
    }
}
