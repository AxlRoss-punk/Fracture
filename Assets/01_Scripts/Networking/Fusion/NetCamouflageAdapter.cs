using System;
using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.UI;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>B7: el conductor de misión llama tras el movimiento y antes de TODA percepción del host.</summary>
    [DisallowMultipleComponent]
    public sealed class NetCamouflageAdapter : NetworkBehaviour
    {
        [SerializeField] private CamouflageView _hud;
        private NetMissionState _owner;
        private CamouflageSceneConfig _config;
        private CamouflageSettings _settings;
        private readonly List<NetPlayerCamouflage> _players = new List<NetPlayerCamouflage>();
        private readonly List<NetPlayerCamouflage> _current = new List<NetPlayerCamouflage>();

        internal void Initialize(NetMissionState owner)
        {
            if (_owner) return;
            var scene = NetMissionWorld.Instance.gameObject.scene;
            // El cliente no resuelve ni valida el censo de volúmenes. Solo presenta la foto del host.
            if (HasStateAuthority)
            {
                _config = CamouflageSceneConfig.ResolveFor(scene, owner.Features.Profile);
                _settings = _config.Settings;
            }
            if (!_hud) foreach (var root in scene.GetRootGameObjects())
                foreach (var view in root.GetComponentsInChildren<CamouflageView>(true))
                    if (view.isActiveAndEnabled)
                    { if (_hud) throw new ArgumentException("Dos vistas de camuflaje en la escena."); _hud = view; }
            if (!_hud || !_hud.IsConfigured || _hud.gameObject.scene != scene)
                throw new ArgumentException("B7 requiere CamouflageView activo y configurado en el HUD de la escena.");
            _owner = owner;
            if (HasStateAuthority) owner.Features.WorldInvalidated += Invalidated;
            _hud.Present(CamouflageStatus.Outside);
        }

        private bool Active(NetPlayerCamouflage view, bool restarting)
        {
            var player = view.GetComponent<NetPlayer>();
            var life = view.GetComponent<NetLife>();
            var abilities = view.GetComponent<NetAbilities>();
            var capsule = view.GetComponent<CharacterController>();
            return !restarting && _owner.Features.AdmissionOpen && !_owner.Completed
                && (!_owner.Saves || !_owner.Saves.BlocksGameplay) && player.isActiveAndEnabled && player.CampaignReady
                && life && life.isActiveAndEnabled && life.IsHostInitialized && !life.IsDowned
                && abilities && abilities.isActiveAndEnabled && abilities.ResourceActive && capsule && capsule.enabled;
        }

        internal bool SampleBeforePerception(in SimulationStep step, bool restarting)
        {
            if (!_owner || !HasStateAuthority || !Runner.IsForward) return true;
            _current.Clear();
            // Primero validar el lote completo: no dejar medio censo aplicado ante un prefab incompleto.
            foreach (var player in NetPlayer.All)
            {
                if (!player || player.Runner != Runner || !player.Object || !player.Object.IsValid
                    || player.CampaignEpoch != _owner.CampaignEpoch) continue;
                var view = player.GetComponent<NetPlayerCamouflage>();
                if (!view || !view.isActiveAndEnabled || !view.HasStateAuthority || !player.GetComponent<CharacterController>()
                    || !player.GetComponent<NetLife>())
                { _owner.RejectResourceConfiguration("Avatar B7 sin NetPlayerCamouflage, cápsula o NetLife activos."); return false; }
                _current.Add(view);
            }
            foreach (var previous in _players)
                if (previous && previous.Object && previous.Object.IsValid && !_current.Contains(previous))
                { previous.Observe(_owner, false); Apply(previous, CamouflageEffect.None); }
            _players.Clear(); _players.AddRange(_current);
            foreach (var view in _players)
                view.Sample(_owner, _config, _settings, Active(view, restarting), step);
            foreach (var view in _players) Apply(view, CamouflageRules.EffectFor(_settings, view.Status));
            return true;
        }

        /// <summary>Tras vida/victoria/recolocación, publicar Outside en el mismo tick, sin avanzar otra vez el reloj.</summary>
        internal void EndStep(bool restarting = false)
        {
            if (!_owner || !HasStateAuthority || !Runner.IsForward) return;
            foreach (var view in _players)
            {
                if (!view || !view.Object || !view.Object.IsValid) continue;
                view.Observe(_owner, Active(view, restarting));
                Apply(view, CamouflageRules.EffectFor(_settings, view.Status));
            }
        }

        private void Invalidated(ulong epoch) => EndStep(restarting: true);

        private void Apply(NetPlayerCamouflage player, CamouflageEffect effect)
        {
            if (!HasStateAuthority) return;
            foreach (var controller in NetSentinel.All)
            {
                if (!controller) continue;
                var sentinel = controller.GetComponent<NetSentinel>();
                if (sentinel && sentinel.Runner == Runner && sentinel.HasStateAuthority)
                    controller.SetTargetCamouflage(player.transform, effect);
            }
        }

        public override void Render()
        {
            if (!_owner || !_hud) return;
            CamouflageStatus status = CamouflageStatus.Outside;
            if (_owner.ProfileCompatible && _owner.Features.AdmissionOpen && !_owner.Completed
                && (!_owner.Saves || !_owner.Saves.BlocksGameplay))
                foreach (var player in NetPlayer.All)
                {
                    if (!player || player.Runner != Runner || !player.Object || !player.Object.IsValid
                        || !player.HasInputAuthority || !player.CampaignReady || player.CampaignEpoch != _owner.CampaignEpoch) continue;
                    var view = player.GetComponent<NetPlayerCamouflage>();
                    var life = player.GetComponent<NetLife>();
                    if (view && life && !life.IsDowned && view.WorldEpoch == _owner.WorldEpoch
                        && view.LifeGeneration == life.LifeGeneration) status = view.Status;
                    break;
                }
            _hud.Present(status);
        }

        internal void Shutdown()
        {
            if (_owner && HasStateAuthority)
            {
                _owner.Features.WorldInvalidated -= Invalidated;
                foreach (var player in _players) if (player) Apply(player, CamouflageEffect.None);
            }
            _players.Clear(); _current.Clear(); _owner = null; _config = null;
            if (_hud) _hud.Present(CamouflageStatus.Outside);
        }
        public override void Despawned(NetworkRunner runner, bool hasState) => Shutdown();
    }
}
