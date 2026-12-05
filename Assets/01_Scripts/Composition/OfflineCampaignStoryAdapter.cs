using System;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.Physics;
using Fracture.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Offline
{
    /// <summary>Enlace local de las fuentes existentes; no requiere componentes ni referencias nuevas en escena.</summary>
    public sealed class OfflineCampaignStoryAdapter : IDisposable
    {
        private readonly HudPresenter _hud;
        private readonly MissionDirector _mission;
        private MagnetismMechanism _receiver;
        private NexusEncounter _nexus;
        private readonly AmbushEdge _nexusDefence = new AmbushEdge(); // D-062: S2 cuenta como la emboscada de NEXUS.

        public OfflineCampaignStoryAdapter(HudPresenter hud, MissionBriefingView briefing,
            MissionDirector mission, OfflineCampaignAdapter campaign, Scene scene)
        {
            _hud = hud; _mission = mission;
            var context = campaign ? campaign.Snapshot : default;
            LevelId level = context.IsValid ? context.Current.Id : briefing ? briefing.StoryLevel : LevelId.None;
            _hud.BindStory(level, context.RunId, briefing, mission.Snapshot);
            var config = MagnetismSceneConfig.FindFor(scene);
            if (config && config.Mechanism)
            {
                _receiver = config.Mechanism;
                _hud.SetStoryReceiver(mission.Snapshot.Epoch, _receiver.IsActive);
                _receiver.StateChanged += OnReceiver;
            }
            foreach (var encounter in UnityEngine.Object.FindObjectsByType<NexusEncounter>())
                if (encounter.gameObject.scene == scene)
                {
                    _nexus = encounter;
                    if (_nexus.HasSnapshot)
                    {
                        _hud.SetStoryNexus(_nexus.Snapshot);
                        _nexusDefence.Observe(_nexus.Snapshot.Epoch, _nexus.Snapshot.DefenceActivated); // Foto inicial: sin aviso.
                    }
                    _nexus.SnapshotChanged += OnNexus;
                    break;
                }
        }
        private void OnReceiver(bool active)
        { if (_hud && _mission) _hud.SetStoryReceiver(_mission.Snapshot.Epoch, active); }
        private void OnNexus(NexusSnapshot snapshot)
        {
            if (!_hud) return;
            _hud.SetStoryNexus(snapshot);
            if (_nexusDefence.Observe(snapshot.Epoch, snapshot.DefenceActivated)) _hud.ShowNotice(AmbushRules.Notice);
        }
        public void Dispose()
        {
            if (_receiver) _receiver.StateChanged -= OnReceiver;
            if (_nexus) _nexus.SnapshotChanged -= OnNexus;
            _receiver = null; _nexus = null;
        }
    }
}
