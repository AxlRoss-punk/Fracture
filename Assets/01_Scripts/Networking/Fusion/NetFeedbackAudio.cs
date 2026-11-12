using Fracture.Contracts;
using Fracture.UI;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Sonidos provisionales en la sala cooperativa (F4-03). Observa solo el estado replicado y confirmado:
    /// estabilizador activado, victoria, derribo y reaparición del jugador local y sus propias habilidades
    /// (cuando cambia el tick de recarga confirmado por el host). El estado inicial al entrar no suena
    /// (sin sonidos históricos) y un reinicio de misión reajusta las referencias.
    /// </summary>
    public sealed class NetFeedbackAudio : MonoBehaviour
    {
        private NetPlayer _local;
        private NetMissionState _mission;
        private bool _hasBaseline;
        private bool _firstActivated, _secondActivated, _completed, _downed;
        private uint _restartCount;
        private int _pushReady, _gravityReady;
        // Relevo 2 R2-05: identidad de vida observada, también cuando Downed no cambia entre snapshots.
        private int _lifeGeneration;
        private bool _report;

        private void Awake()
        {
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
        }

        private void Update()
        {
            if (_local == null || _local.Object == null || !_local.Object.IsValid)
            {
                _local = null;
                _hasBaseline = false;
                foreach (NetPlayer player in NetPlayer.All)
                    if (player != null && player.Object != null && player.Object.IsValid && player.HasInputAuthority) { _local = player; break; }
                if (_local == null) return;
            }
            if (_mission == null) _mission = FindFirstObjectByType<NetMissionState>();
            NetLife life = _local.GetComponent<NetLife>();
            NetAbilities abilities = _local.GetComponent<NetAbilities>();
            if (_mission == null || life == null || abilities == null) return;

            if (!_hasBaseline || _mission.RestartCount != _restartCount)
            {
                // Estado inicial o reinicio: se toma como referencia sin reproducir nada.
                _hasBaseline = true;
                _restartCount = _mission.RestartCount;
                _firstActivated = _mission.FirstActivated; _secondActivated = _mission.SecondActivated;
                _completed = _mission.Completed; _downed = life.IsDowned;
                _lifeGeneration = life.LifeGeneration;
                _pushReady = abilities.PushReadyTick; _gravityReady = abilities.GravityReadyTick;
                return;
            }

            if ((_mission.FirstActivated && !_firstActivated) || (_mission.SecondActivated && !_secondActivated)) Cue(SoundCue.Activate);
            if (_mission.Completed && !_completed) Cue(SoundCue.Victory);
            if (life.IsDowned && !_downed) Cue(SoundCue.Down);
            // Relevo 2 R2-05: R puede recolocar y reactivar dentro del mismo tick, sin publicar Downed=true.
            else if (!life.IsDowned && (_downed || life.LifeGeneration != _lifeGeneration)) Cue(SoundCue.Respawn);
            if (abilities.PushReadyTick != _pushReady && abilities.PushReadyTick > 0) Cue(SoundCue.Push);
            if (abilities.GravityReadyTick != _gravityReady && abilities.GravityReadyTick > 0) Cue(SoundCue.Gravity);

            _firstActivated = _mission.FirstActivated; _secondActivated = _mission.SecondActivated;
            _completed = _mission.Completed; _downed = life.IsDowned;
            _lifeGeneration = life.LifeGeneration;
            _pushReady = abilities.PushReadyTick; _gravityReady = abilities.GravityReadyTick;
        }

        private void Cue(SoundCue cue)
        {
            ProvisionalSounds.Play(cue);
            if (_report) Debug.Log("[Sonido] " + cue + " (jugador local " + _local.Object.InputAuthority.PlayerId + ")");
        }
    }
}
