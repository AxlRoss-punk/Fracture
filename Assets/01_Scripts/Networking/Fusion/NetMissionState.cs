using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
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
        [Networked] public CampaignRuleset FeatureRuleset { get; set; }
        [Networked] public ulong FeatureSignature { get; set; }
        [Networked] public uint FeatureRevision { get; set; }
        [Networked] public ulong RunId { get; set; }
        [Networked] public ulong WorldEpoch { get; set; }
        [Networked] public byte DefeatedBossMask { get; set; }
        [Networked] public AbilityPermissionMask GrantedAbilities { get; set; }
        [Networked] public ulong ProgressionRevision { get; set; }
        [Networked] public ulong ProgressionWorldEpoch { get; set; }
        [Networked] public ulong UnlockOrigin { get; set; }
        [Networked] public byte TrapArmedMask { get; set; }
        [Networked, Capacity(EnvironmentalTrapSceneConfig.Capacity)] public NetworkArray<ulong> TrapGenerations => default;
        public NetProgressionAdapter Progression { get; private set; }
        public NetResourceWorld Resources { get; private set; }
        public NetEquipmentAdapter Equipment { get; private set; }
        public NetGrenadeWorld Grenades { get; private set; }
        public NetCamouflageAdapter Camouflage { get; private set; }
        public NetSaveAdapter Saves { get; private set; }
        public PlayerHealthSceneConfig HealthConfig { get; private set; }
        private readonly EquipmentCarry _equipmentCarry = new EquipmentCarry();
        private readonly EnergyCarry _energyCarry = new EnergyCarry();
        private NetAmbushAdapter _ambush;
        private bool _ambushResolved;
        private CampaignFeatureSceneConfig _features;
        private CampaignFeatureProfile _profile = CampaignFeatureProfile.Legacy;
        public CampaignRuntimePorts Features => _features ? _features.Runtime : null;
        public bool ProfileCompatible { get; private set; }
        private bool _profileRejected;
        private bool _featureRestartPending;
        public bool AcceptsFeatures(in NetPlayerInput input) => !_profileRejected
            && (_profile.Ruleset == CampaignRuleset.Legacy || (ProfileCompatible && Features != null))
            && (Features == null || Features.AdmissionOpen)
            && (!Saves || !Saves.BlocksGameplay)
            && NetWindInputPolicy.MatchesFeatures(input, _profile, Features?.RunId ?? RunId, Features?.WorldEpoch ?? WorldEpoch);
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
        [Networked] public ulong DeviceEpoch { get; set; }
        [Networked] public LevelId DeviceLevel { get; set; }
        [Networked] public NetworkBool DeviceBlocking { get; set; }
        [Networked] public ulong DeviceCatalogSignature { get; set; }
        [Networked] public int DevicePieceCount { get; set; }
        [Networked, Capacity(DeviceAssemblyCatalog.Capacity)] public NetworkArray<ulong> DevicePieces => default;
        private DeviceAssemblySceneConfig _device;
        private DeviceAssemblyRules _deviceRules;
        private readonly DeviceAssemblyReplica _deviceReplica = new DeviceAssemblyReplica();
        private ulong _shownDeviceEpoch;
        private int _shownDeviceCount = -1;
        private bool _deviceMismatchReported;
        private readonly MissionCollectionReplica _collectionReplica = new MissionCollectionReplica();

        private bool _report;
        private bool _shown;
        private uint _shownRevision;
        private ulong _shownEpoch;
        private string _last = string.Empty;
        private NetMissionWorld _hostWorld;

        public override void Spawned()
        {
            _deviceReplica.Clear(); _shownDeviceEpoch = 0; _shownDeviceCount = -1; _deviceMismatchReported = false;
            _deviceRules = null;
            Current = this;
            var scene = NetMissionWorld.Instance ? NetMissionWorld.Instance.gameObject.scene : gameObject.scene;
            if (!CampaignFeatureSceneConfig.TryResolve(scene, out _features, out _profile, out string diagnostic))
            { RejectProfile(diagnostic); return; }
            if (HasStateAuthority)
            {
                FeatureRuleset = _profile.Ruleset; FeatureSignature = _profile.Signature; FeatureRevision = 1;
                if (_features && _profile.Ruleset == CampaignRuleset.D058)
                {
                    var campaignScope = FusionCampaignAdapter.ForRunner(Runner);
                    var ports = _features.BindAuthority(this, campaignScope?.ActionRunId ?? 0, CampaignEpoch);
                    RunId = ports.RunId; WorldEpoch = ports.WorldEpoch;
                }
                ProfileCompatible = true;
            }
            else ValidateProfile();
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
            _device = world && !_profile.Uses(CampaignSystems.Equipment) ? DeviceAssemblySceneConfig.FindFor(world.gameObject.scene) : null;
            if (_device)
            {
                if (HasStateAuthority)
                {
                    _deviceRules = _device.CreateRules();
                    _deviceRules.SnapshotChanged += PublishDevice;
                    _device.Bind(this, _deviceRules.Snapshot, CollectDevice);
                    PublishDevice(_deviceRules.Snapshot);
                }
                else _device.Bind(this, _device.Snapshot, null);
            }
            else if (HasStateAuthority) PublishDevice(DeviceAssemblySnapshot.Unrestricted);
            EnsureProgression();
            EnsureResources();
            EnsureEquipment();
            EnsureGrenades();
            EnsureHealth();
            EnsureSaves();
            EnsureCamouflage();
        }
        private void EnsureCamouflage()
        {
            if (!ProfileCompatible || Features == null || !_profile.Uses(CampaignSystems.Camouflage) || Camouflage) return;
            try
            {
                var camouflage = GetComponent<NetCamouflageAdapter>();
                if (!camouflage || !camouflage.isActiveAndEnabled)
                    throw new System.ArgumentException("Falta NetCamouflageAdapter activo en Mision_Estado_Red B7.");
                camouflage.Initialize(this); Camouflage = camouflage;
            }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
            { RejectProfile(error.Message); }
        }
        private void EnsureHealth()
        {
            if (!ProfileCompatible || !_profile.Uses(CampaignSystems.Health) || HealthConfig) return;
            try
            {
                HealthConfig = PlayerHealthSceneConfig.ResolveFor(NetMissionWorld.Instance.gameObject.scene, _profile);
                if (!HealthConfig) throw new System.ArgumentException("Falta PlayerHealthSceneConfig para Health.");
                HealthConfig.Validate(_profile);
                NetHud.ValidateHealth(NetMissionWorld.Instance.gameObject.scene);
            }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
            { RejectProfile(error.Message); }
        }
        private void EnsureSaves()
        {
            if (!ProfileCompatible || Features == null || !_profile.Uses(CampaignSystems.ManualSaves) || Saves) return;
            try
            {
                var saves = GetComponent<NetSaveAdapter>();
                if (!saves || !saves.isActiveAndEnabled || !Resources || !Equipment || Progression == null)
                    throw new System.ArgumentException("ManualSaves requiere NetSaveAdapter y B1/B2/B3 completos.");
                saves.Initialize(this); Saves = saves;
            }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
            { RejectProfile(error.Message); }
        }
        private void EnsureEquipment()
        {
            if (!ProfileCompatible || Features == null || !_profile.Uses(CampaignSystems.Equipment) || Equipment) return;
            try
            {
                var equipment = GetComponent<NetEquipmentAdapter>();
                if (!equipment || !equipment.isActiveAndEnabled || !Resources)
                    throw new System.ArgumentException("Mision_Estado_Red D058/Equipment sin NetEquipmentAdapter o B2 activo.");
                equipment.Initialize(this, FusionCampaignAdapter.ForRunner(Runner)?.Equipment ?? _equipmentCarry);
                Equipment = equipment;
            }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
            { RejectProfile(error.Message); }
        }
        private void EnsureGrenades()
        {
            if (!ProfileCompatible || Features == null || !_profile.Uses(CampaignSystems.Grenades) || Grenades || !Equipment) return;
            try
            {
                var grenades = GetComponent<NetGrenadeWorld>();
                if (!grenades || !grenades.isActiveAndEnabled) throw new System.ArgumentException("Falta NetGrenadeWorld activo en Mision_Estado_Red.");
                grenades.Initialize(this, Equipment.Carry); Grenades = grenades;
            }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException) { RejectProfile(error.Message); }
        }
        private void EnsureResources()
        {
            if (!ProfileCompatible || Features == null || !_profile.Uses(CampaignSystems.Energy) || Resources) return;
            try
            {
                var resources = GetComponent<NetResourceWorld>();
                if (!resources || !resources.isActiveAndEnabled) throw new System.ArgumentException("Mision_Estado_Red D058/Energy sin NetResourceWorld activo.");
                resources.Initialize(this, FusionCampaignAdapter.ForRunner(Runner)?.EnergyResources ?? _energyCarry);
                Resources = resources;
            }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
            { RejectProfile(error.Message); }
        }
        internal void RejectResourceConfiguration(string diagnostic) => RejectProfile(diagnostic);
        private void EnsureProgression()
        {
            if (!ProfileCompatible || Features == null || !_profile.Uses(CampaignSystems.BossPermissions) || Progression != null) return;
            try
            { Progression = new NetProgressionAdapter(this, FusionCampaignAdapter.ForRunner(Runner)?.BossProgression ?? new BossProgressionCarry()); }
            catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
            { RejectProfile(error.Message); }
        }

        private DevicePickupReason CollectDevice(DevicePickupRequest request)
            => HasStateAuthority && Runner.IsForward && _deviceRules != null
                ? _deviceRules.TryCollect(request) : DevicePickupReason.Unavailable;
        internal void ObserveDevicePlayer(PlayerId player, ulong generation, bool active)
        { if (HasStateAuthority && _deviceRules != null) _deviceRules.ObservePlayer(player, generation, active); }
        internal void RemoveDevicePlayer(PlayerId player) { if (HasStateAuthority) _deviceRules?.RemovePlayer(player); }
        internal void ResetDeviceForRestart()
        {
            if (HasStateAuthority && _deviceRules != null)
                _deviceRules.RestartLevel(DeviceAssemblySceneConfig.NextEpoch(_deviceRules.Snapshot.Epoch));
        }
        private void PublishDevice(DeviceAssemblySnapshot snapshot)
        {
            if (!HasStateAuthority) return;
            DeviceEpoch = snapshot.Epoch; DeviceLevel = snapshot.Level; DeviceBlocking = snapshot.BlockingEnabled;
            DeviceCatalogSignature = snapshot.Catalog?.Signature ?? 0; DevicePieceCount = snapshot.Count;
            for (int i = 0; i < DeviceAssemblyCatalog.Capacity; ++i) DevicePieces.Set(i, i < snapshot.Count ? snapshot[i] : 0);
            if (_device) _device.Publish(this, snapshot);
        }
        private void PresentDevice()
        {
            if (!_device || HasStateAuthority || DeviceEpoch == 0
                || (_shownDeviceEpoch == DeviceEpoch && _shownDeviceCount == DevicePieceCount)) return;
            if (DevicePieceCount < 0 || DevicePieceCount > DeviceAssemblyCatalog.Capacity) return;
            var pieces = new ulong[DevicePieceCount];
            for (int i = 0; i < pieces.Length; ++i) pieces[i] = DevicePieces[i];
            if (DeviceLevel != _device.Level || !_deviceReplica.TryApply(DeviceBlocking ? _device.Catalog : null, DeviceLevel, DeviceEpoch,
                DeviceBlocking, DeviceCatalogSignature, pieces))
            {
                _device.Publish(this, new DeviceAssemblySnapshot(null, DeviceLevel, DeviceEpoch, true, null));
                if (!_deviceMismatchReported) Debug.LogError("[Red] Catálogo del dispositivo incompatible con el host; usar la misma build y datos.", this);
                _deviceMismatchReported = true; return;
            }
            _shownDeviceEpoch = DeviceEpoch; _shownDeviceCount = DevicePieceCount;
            _device.Publish(this, _deviceReplica.Snapshot);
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
            if (!HasStateAuthority || !ProfileCompatible || world == null || !world.IsHostReady) return;
            if (_profile.Ruleset == CampaignRuleset.D058 && Features == null)
            { RejectProfile("Se perdió la configuración de campaña. Vuelve a iniciar la partida."); return; }
            if (Features != null && WorldEpoch != Features.WorldEpoch)
            { WorldEpoch = Features.WorldEpoch; ++FeatureRevision; }
            var step = new SimulationStep((ulong)Runner.Tick.Raw, Runner.DeltaTime, (double)Runner.Tick.Raw * Runner.DeltaTime);
            if (HealthConfig)
            {
                if (!Runner.IsForward) return;
                try
                {
                    foreach (var player in NetPlayer.All)
                    {
                        if (!player || player.Runner != Runner) continue;
                        var life = player.GetComponent<NetLife>();
                        if (!life) throw new System.ArgumentException("Avatar Health sin NetLife.");
                        life.InitializeHealth(HealthConfig);
                    }
                }
                catch (System.Exception error) when (error is System.ArgumentException || error is System.InvalidOperationException)
                { RejectProfile(error.Message); return; }
            }
            if (Saves)
            {
                try
                {
                    if (!Saves.PrepareArrival(step)) { Camouflage?.EndStep(); return; }
                    if (HealthConfig && Saves.BlocksGameplay) { Camouflage?.EndStep(); Saves.EndStep(step, false); return; }
                }
                catch (System.Exception error) { RejectProfile(error.Message); return; }
            }
            var nexus = NetNexusWorld.EnsureForRunner(Runner);
            if (nexus && !Runner.IsForward) return;
            var campaign = FusionCampaignAdapter.ForRunner(Runner);
            if ((nexus || Progression != null) && Runner.IsForward)
                foreach (var life in NetLife.All)
                    if (life && life.Runner == Runner) life.PrepareNexusRetry(step);
            bool nexusRestart = world.IsRestarting || (campaign != null && campaign.RestartPending(step.Tick))
                || (Saves && Saves.FullRestartRequested);
            if (HealthConfig && nexusRestart)
            { Saves.ResolveHealthRecovery(step); Camouflage?.EndStep(true); Equipment?.EndStep(); Resources?.EndStep(); Saves.EndStep(step, true); return; }
            if (!nexusRestart) Progression?.SyncWorld();
            if (nexus) nexus.PrepareTick(step, nexusRestart);
            // D-062: como S2, antes de los Centinelas; solo el host y derivado del inventario común.
            if (!StepAmbush(world, step, nexusRestart)) return;
            // B7: todas las poses ya avanzaron. Publicar todos los objetivos antes del primer sensor.
            if (Camouflage && !Camouflage.SampleBeforePerception(step, nexusRestart)) return;
            // Relevo A1 (D-017): ordenar Centinela, TODAS las vidas y victoria tras habilidades/movimiento.
            foreach (var sentinel in NetSentinel.All)
                if (sentinel != null && (Progression == null || !nexusRestart)) sentinel.GetComponent<NetSentinel>()?.ResolveAfterTick(step);
            if (HealthConfig)
            {
                foreach (var life in NetLife.All) if (life && life.Runner == Runner) life.ResolveHealthDamage(step);
                if (Saves.ResolveHealthRecovery(step))
                { Camouflage?.EndStep(); Equipment?.EndStep(); Resources?.EndStep(); Saves.EndStep(step, false); return; }
                foreach (var life in NetLife.All) if (life && life.Runner == Runner) life.ResolveHealthRespawn(step);
            }
            else foreach (NetLife life in NetLife.All)
                if (life != null) life.ResolveAfterTick(step);
            world.EndStepOnce(step, restarting: (nexus || Progression != null) && nexusRestart);
            if (_featureRestartPending && !world.IsRestarting)
            {
                Features.ResumeAfterRestore();
                _featureRestartPending = false;
            }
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
            if (Completed) Grenades?.Runtime?.EndLevel();
            if (!Runner.IsResimulation) campaign?.EndMissionTick(step, Completed);
            if (nexus) nexus.PublishAndIntegrate(step, nexusRestart);
            Progression?.PublishTraps();
            Equipment?.EndStep();
            Resources?.EndStep();
            Camouflage?.EndStep(nexusRestart);
            Saves?.EndStep(step, nexusRestart);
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
            if (Features != null)
            {
                Features.InvalidateWorld(checked(Features.WorldEpoch + 1));
                WorldEpoch = Features.WorldEpoch; ++FeatureRevision;
                _featureRestartPending = true;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Camouflage) Camouflage.Shutdown(); Camouflage = null;
            if (Grenades) Grenades.Shutdown(); Grenades = null;
            if (Equipment) Equipment.Shutdown(); Equipment = null;
            Progression?.Dispose(); Progression = null;
            if (_features) _features.Release(this);
            _features = null; ProfileCompatible = false;
            if (_deviceRules != null) _deviceRules.SnapshotChanged -= PublishDevice;
            if (_device) _device.Release(this);
            _deviceRules = null; _device = null;
            if (Current == this) Current = null;
            if (_hostWorld != null) _hostWorld.RestartStarted -= CloseAdmission;
            _hostWorld = null;
        }

        public override void Render()
        {
            if (!HasStateAuthority) ValidateProfile();
            if (!ProfileCompatible) return;
            EnsureProgression();
            EnsureResources();
            EnsureEquipment();
            EnsureGrenades();
            if (!ProfileCompatible) return;
            EnsureHealth();
            if (!ProfileCompatible) return;
            EnsureSaves();
            EnsureCamouflage();
            if (Progression != null && !Progression.Present()) { RejectProfile("Progresión de jefes incompatible con el anfitrión."); return; }
            PresentDevice();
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
        private void ValidateProfile()
        {
            if (_profileRejected) return;
            if (FeatureRevision == 0) { ProfileCompatible = false; return; }
            if (!_profile.Matches(FeatureRuleset, FeatureSignature))
            { RejectProfile("Contenido de campaña incompatible. Usa la misma versión que el anfitrión."); return; }
            try
            {
                if (_features && FeatureRuleset == CampaignRuleset.D058)
                    _features.ObserveReplica(this, FeatureRuleset, FeatureSignature, RunId, WorldEpoch);
                ProfileCompatible = true;
            }
            catch (System.ArgumentException error) { RejectProfile(error.Message); }
        }
        private bool StepAmbush(NetMissionWorld world, in SimulationStep step, bool restarting)
        {
            if (!Runner.IsForward || Equipment == null) return true;
            if (!_ambushResolved)
            {
                _ambushResolved = true;
                try { _ambush = NetAmbushAdapter.Create(world.gameObject.scene); }
                catch (System.ArgumentException error) { RejectProfile(error.Message); return false; }
            }
            _ambush?.Step(Runner, Equipment.Rules, step, restarting);
            return true;
        }

        private void RejectProfile(string diagnostic)
        {
            ProfileCompatible = false;
            if (_profileRejected) return;
            _profileRejected = true;
            if (_features) _features.Reject(diagnostic);
            SessionLaunch.SetNotice(diagnostic);
            Debug.LogError("[Campaña] " + diagnostic, this);
            var gateway = FusionSessionGateway.Active;
            if (gateway && gateway.Runner == Runner) gateway.RejectFeatureProfile(diagnostic);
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
