using System;
using Fracture.Contracts;
using Fracture.UI;
using Fusion;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Proyecta las fotos del host; nunca consulta ni ejecuta física del cliente.</summary>
    public sealed class NetCampaignStoryAdapter
    {
        private bool _bound;
        private Guid _run;
        private LevelId _level;
        private ulong _campaignEpoch;

        public void Present(HudPresenter hud, MissionBriefingView briefing, CampaignSnapshot campaign,
            MissionSnapshot mission, NetworkRunner runner)
        {
            // Las ranuras clásicas pueden existir un frame antes de la primera publicación del host:
            // el HUD recibe la foto como antes, pero la historia espera a la primera publicación.
            if (mission.Epoch == 0) { hud.SetMission(mission); return; }
            LevelId level = campaign.IsValid ? campaign.Current.Id : briefing ? briefing.StoryLevel : LevelId.None;
            if (!_bound || _run != campaign.RunId || _level != level || _campaignEpoch != campaign.Epoch)
            {
                _bound = true; _run = campaign.RunId; _level = level; _campaignEpoch = campaign.Epoch;
                hud.BindStory(level, _run, briefing, mission);
            }
            hud.SetMission(mission);
            var magnetism = NetMagnetismWorld.ForRunner(runner);
            if (magnetism && magnetism.Object && magnetism.Object.IsValid)
                hud.SetStoryReceiver(mission.Epoch, magnetism.State.MechanismActive);
            var nexus = NetNexusWorld.ForRunner(runner);
            if (nexus && nexus.Object && nexus.Object.IsValid && nexus.State.Epoch != 0)
                hud.SetStoryNexus(nexus.State.ToSnapshot());
        }
        public void Unbind() => _bound = false;
    }
}
