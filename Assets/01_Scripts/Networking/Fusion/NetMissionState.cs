using Fracture.Contracts;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>
    /// Estado de la misión replicado (F3-06b). El host copia el MissionSnapshot del MVP a propiedades de red;
    /// los clientes lo proyectan sobre los estabilizadores y la salida. -fracture-report registra los cambios.
    /// </summary>
    public sealed class NetMissionState : NetworkBehaviour, IAfterTick
    {
        /// <summary>Estado listo para consumidores locales; nunca leer propiedades antes de Spawned.</summary>
        public static NetMissionState Current { get; private set; }
        [Networked] public uint Revision { get; set; }
        [Networked] public ulong CampaignEpoch { get; set; }
        [Networked] public NetworkBool FirstActivated { get; set; }
        [Networked] public NetworkBool SecondActivated { get; set; }
        [Networked] public float FirstProgress { get; set; }
        [Networked] public float SecondProgress { get; set; }
        [Networked] public NetworkBool Completed { get; set; }
        [Networked] public uint RestartCount { get; set; }
        /// <summary>R-02: tiempo de misión del director (época propia, se congela al ganar y vuelve a 0 al reiniciar).</summary>
        [Networked] public float MissionTime { get; set; }
        [Networked] public ulong MissionEpoch { get; set; }
        [Networked] public int MilestoneCount { get; set; }
        [Networked] public byte MilestoneMask { get; set; }
        [Networked, Capacity(MissionMilestone.Capacity)] public NetworkArray<ulong> MilestoneIds => default;
        private readonly MissionCollectionReplica _collectionReplica = new MissionCollectionReplica();

        private bool _report;
        private bool _shown;
        private uint _shownRevision;
        private ulong _shownEpoch;
        private string _last = string.Empty;
        private NetMissionWorld _hostWorld;

        public override void Spawned()
        {
            Current = this;
            foreach (string argument in System.Environment.GetCommandLineArgs())
                if (argument == "-fracture-report") _report = true;
            NetMissionWorld world = NetMissionWorld.Instance;
            if (HasStateAuthority && world != null)
            {
                _hostWorld = world;
                _hostWorld.RestartStarted += CloseAdmission;
                // Relevo A5: MissionSession usa una época propia, incluso en la primera carga.
                world.PrepareNewSession((double)Runner.Tick.Raw * Runner.DeltaTime);
            }
        }

        private void Publish(NetMissionWorld world)
        {
            // Relevo A1: publicar el resultado final del tick, incluido un derribo, una victoria o un reinicio.
            MissionSnapshot snapshot = world.Director.Snapshot;
            MissionTime = (float)snapshot.MissionTime;
            int count = snapshot.UsesCollection ? snapshot.Count : 0;
            byte mask = 0;
            for (int i = 0; i < count; ++i) if (snapshot[i].IsActivated) mask |= (byte)(1 << i);
            bool changed = FirstActivated != snapshot.First.IsActivated || SecondActivated != snapshot.Second.IsActivated
                || Completed != snapshot.IsCompleted || !Mathf.Approximately(FirstProgress, snapshot.First.Progress)
                || !Mathf.Approximately(SecondProgress, snapshot.Second.Progress)
                || MilestoneCount != count || MilestoneMask != mask || (count > 0 && MissionEpoch != snapshot.Epoch);
            for (int i = 0; i < MissionMilestone.Capacity; ++i)
            {
                ulong id = i < count ? snapshot[i].Id.Value : 0;
                if (MilestoneIds[i] != id) { MilestoneIds.Set(i, id); changed = true; }
            }
            MissionEpoch = snapshot.Epoch;
            MilestoneCount = count; MilestoneMask = mask;
            if (!changed) return;
            FirstActivated = snapshot.First.IsActivated;
            SecondActivated = snapshot.Second.IsActivated;
            FirstProgress = snapshot.First.Progress;
            SecondProgress = snapshot.Second.Progress;
            Completed = snapshot.IsCompleted;
            Revision++;
        }

        /// <summary>Después de todos los FixedUpdateNetwork del tick: cierra el paso de la misión (revisión de Codex).</summary>
        public void AfterTick()
        {
            NetMissionWorld world = NetMissionWorld.Instance;
            if (!HasStateAuthority || world == null || !world.IsHostReady) return;
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime);
            var nexus = NetNexusWorld.EnsureForRunner(Runner);
            if (nexus && !Runner.IsForward) return;
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if (nexus && Runner.IsForward)
                foreach (var life in NetLife.All)
                    if (life && life.Runner == Runner) life.PrepareNexusRetry(step);
            bool nexusRestart = world.IsRestarting || (campaign != null && campaign.RestartPending(step.Tick));
            if (nexus) nexus.PrepareTick(step, nexusRestart);
            // Relevo A1 (D-017): ordenar Centinela, TODAS las vidas y victoria tras habilidades/movimiento.
            foreach (var sentinel in NetSentinel.All)
                if (sentinel != null) sentinel.GetComponent<NetSentinel>()?.ResolveAfterTick(step);
            foreach (NetLife life in NetLife.All)
                if (life != null) life.ResolveAfterTick(step);
            world.EndStepOnce(step, restarting: nexus && nexusRestart);
            foreach (NetPlayer player in NetPlayer.All)
            {
                if (player == null || !player.CampaignReady || (nexus && nexusRestart)) continue;
                NetLife life = player.GetComponent<NetLife>();
                if (life == null) continue;
                world.EvaluatePlayer(new PlayerId(checked((ulong)player.Object.InputAuthority.PlayerId)),
                    life.State, player.transform.position, step);
            }
            Publish(world);
            RestartCount = world.RestartCount;
            if (!Runner.IsResimulation) campaign?.EndMissionTick(step, Completed);
            if (nexus) nexus.PublishAndIntegrate(step, nexusRestart);
            // Relevo A4 (D-029): incluye el tick completo del reinicio y el resultado definitivo de victoria.
            bool open = world.CanAcceptPlayers && (campaign == null || campaign.CanAcceptPlayers);
            if (Runner.SessionInfo.IsValid && Runner.SessionInfo.IsOpen != open)
                Runner.SessionInfo.IsOpen = open;
            if (world.IsRestarting) Runner.GetComponent<NetWorldReport>()?.Capture("reinicio");
            if (!Runner.IsResimulation) SimulationInstrumentation.Observer?.AfterStep(step);
        }

        private void CloseAdmission()
        {
            if (Runner.SessionInfo.IsValid) Runner.SessionInfo.IsOpen = false;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Current == this) Current = null;
            if (_hostWorld != null) _hostWorld.RestartStarted -= CloseAdmission;
            _hostWorld = null;
        }

        public override void Render()
        {
            NetMissionWorld world = NetMissionWorld.Instance;
            if (world == null) return;
            if (_report) Report();
            if (HasStateAuthority) return; // el host ya presenta su propia misión
            if (_shown && _shownRevision == Revision && _shownEpoch == MissionEpoch) return;
            if (!TryGetSnapshot(out var snapshot)) return;
            world.Present(snapshot);
            _shown = true;
            _shownRevision = Revision;
            _shownEpoch = MissionEpoch;
        }

        /// <summary>Entrada tardía reconstruye el estado vigente usando el catálogo de la escena; nunca fuentes locales.</summary>
        public bool TryGetSnapshot(out MissionSnapshot snapshot)
        {
            snapshot = default;
            var world = NetMissionWorld.Instance;
            if (!world || !Object || !Object.IsValid) return false;
            if (MilestoneCount > 0)
            {
                if (MilestoneCount > MissionMilestone.Capacity || !world.Director || !world.Director.UsesCollection) return false;
                var ids = new ObjectiveId[MilestoneCount];
                for (int i = 0; i < ids.Length; ++i) ids[i] = new ObjectiveId(MilestoneIds[i]);
                if (!_collectionReplica.TryApply(world.Director.Milestones, ids, MilestoneMask, MissionEpoch,
                    Revision, Completed, MissionTime)) return false;
                snapshot = _collectionReplica.Snapshot;
                return true;
            }
            if (world.Director && world.Director.UsesCollection) return false;
            if (!world.TryGetObjectiveIds(out var first, out var second)) return false;
            snapshot = new MissionSnapshot(new ObjectiveSnapshot(first, FirstActivated, FirstProgress),
                new ObjectiveSnapshot(second, SecondActivated, SecondProgress), Revision, Completed, MissionTime, MissionEpoch);
            return true;
        }

        private void Report()
        {
            string now = "rev " + Revision + " | A " + (FirstActivated ? "activado" : FirstProgress.ToString("F1"))
                + " | B " + (SecondActivated ? "activado" : SecondProgress.ToString("F1"))
                + " | salida " + (MilestoneCount > 0 ? (MilestoneMask == (1 << MilestoneCount) - 1 ? "abierta" : "cerrada")
                    : FirstActivated && SecondActivated ? "abierta" : "cerrada") + " | victoria " + Completed + " | reinicios " + RestartCount;
            if (now == _last) return;
            _last = now;
            Debug.Log("[Mision] " + (HasStateAuthority ? "host" : "cliente") + " " + now);
        }
    }
}
