using Fracture.Contracts;
using Fracture.Gameplay;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Estado B7 personal persistente. Solo lo escribe el host; el proxy no consulta volúmenes ni sensores.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(NetPlayer), typeof(NetLife))]
    public sealed class NetPlayerCamouflage : NetworkBehaviour, ID058QaCamouflageDiagnostics
    {
        [Networked] public CamouflageStatus Status { get; set; }
        [Networked] public ulong Revision { get; set; }
        [Networked] public ulong WorldEpoch { get; set; }
        [Networked] public int LifeGeneration { get; set; }
        [Networked] public ulong RunId { get; set; }
        private CamouflagePlayerSampler _sampler;
        private NetPlayer _player;
        private NetLife _life;
        private CharacterController _capsule;
        private NetworkButtons _previous;

        public override void Spawned()
        {
            _player = GetComponent<NetPlayer>(); _life = GetComponent<NetLife>();
            _capsule = GetComponent<CharacterController>();
            if (HasStateAuthority) _sampler = new CamouflagePlayerSampler();
        }

        internal void Observe(NetMissionState owner, bool active)
        {
            if (!HasStateAuthority || _sampler == null) return;
            if (_sampler.Observe(owner.Features.WorldEpoch, _life.LifeGeneration, active))
                _previous = GetInput(out NetPlayerInput input) ? input.Buttons : default;
            Publish(owner);
        }

        internal void Sample(NetMissionState owner, CamouflageSceneConfig config, in CamouflageSettings settings,
            bool active, in SimulationStep step)
        {
            if (!HasStateAuthority || _sampler == null) return;
            Observe(owner, active);
            bool hasInput = GetInput(out NetPlayerInput input);
            bool accepted = active && hasInput && input.Capturing
                && input.MatchesContext(_life.LifeGeneration, _player.CampaignEpoch) && owner.AcceptsFeatures(input)
                && float.IsFinite(input.Move.x) && float.IsFinite(input.Move.y);
            bool fired = accepted && (input.Buttons.WasPressed(_previous, NetPlayerInput.ButtonFire)
                || input.Buttons.WasPressed(_previous, NetPlayerInput.ButtonGrenadeThrow));
            // Conservar los botones durante un tick sin entrada; consumir también una muestra rechazada.
            if (hasInput) _previous = input.Buttons;
            // Avatar_Red tiene el origen en el centro. El volumen B7 recibe la base real de su cápsula.
            Vector3 feet = _capsule.transform.TransformPoint(_capsule.center - Vector3.up * (_capsule.height * .5f));
            _sampler.Step(settings, feet, active && config.Contains(feet),
                accepted && input.Buttons.IsSet(NetPlayerInput.ButtonSprint), accepted && input.Move.sqrMagnitude > .0001f,
                fired, step.DeltaTime);
            Publish(owner);
        }

        private void Publish(NetMissionState owner)
        {
            Status = _sampler.State.Status; Revision = _sampler.State.Revision;
            WorldEpoch = owner.Features.WorldEpoch; LifeGeneration = _life.LifeGeneration; RunId = owner.RunId;
            _published = true;
        }

        // B8: diagnóstico de solo lectura del estado real publicado/replicado; no crea reglas.
        private bool _published;
        bool ID058QaCamouflageDiagnostics.QaCamouflageReady => Object && Object.IsValid && WorldEpoch != 0 && RunId != 0
            && (!HasStateAuthority || _published);
        bool ID058QaCamouflageDiagnostics.QaCamouflageAuthority => Object && Object.IsValid && HasStateAuthority;
        bool ID058QaCamouflageDiagnostics.QaCamouflageHasRules => Object && Object.IsValid && HasStateAuthority && _sampler != null && _published;
        ulong ID058QaCamouflageDiagnostics.QaCamouflageRun => RunId;
        ulong ID058QaCamouflageDiagnostics.QaCamouflageEpoch => WorldEpoch;
        ulong ID058QaCamouflageDiagnostics.QaCamouflageRevision => Revision;
        CamouflageStatus ID058QaCamouflageDiagnostics.QaCamouflageStatus => Status;
    }
}
