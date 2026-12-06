using System;
using System.Globalization;
using System.Linq;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Networking.FusionAdapter;
using Fracture.Offline;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.QA
{
    /// <summary>Observador B8, solo con perfil CLI explícito. No escribe estado de juego, no simula entradas
    /// ni concede permisos. Los N2/N3 del humo usan una importación sintética declarada en el menú.</summary>
    public sealed class D058QaRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Player
        {
            public int id;
            public bool localInput, stateAuthority, rules, ready;
            public string generation, resourceGeneration, selectionGeneration, resourceRevision, healthRevision, selectionRevision, camouflageRevision;
            public float energy, health;
            public int weapon, ability, camouflage;
        }
        [Serializable] private sealed class Evidence
        {
            public string contract = D058QaContract.Version, eventName = "sample", role, scene, level, key, room;
            public long utcTicks;
            public int frame, tick, systems, lives, runners, offlineDrivers, actorCount;
            public bool worldClean;
            public bool ready, authority, authorityRules, catalogReady, profileReady, admission, initial;
            public string diagnostic = "", signature, run, epoch, phase, recovery, inventory, shared;
            public string saveRevision, station, seed;
            public string catalogs, contentVersion, networkVersion, catalog, actorStates;
            public Player[] players = Array.Empty<Player>();
        }
        private double _next;
        internal static void Boot()
        {
            var qa = CampaignQaCommandLine.Current;
            if (!qa.IsValid || !qa.D058) return;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), D058QaClosureRuntime.ScenarioFlag) >= 0)
            { D058QaClosureRuntime.Boot(); return; }
            var go = new GameObject("QA-D058-Observer");
            DontDestroyOnLoad(go); go.AddComponent<D058QaRuntime>();
            Debug.Log("[QA-D058-Capabilities] " + D058QaContract.Version);
        }
        private void LateUpdate()
        {
            if (Time.realtimeSinceStartupAsDouble < _next) return;
            _next = Time.realtimeSinceStartupAsDouble + .25;
            var qa = CampaignQaCommandLine.Current;
            var e = new Evidence { utcTicks = DateTime.UtcNow.Ticks, frame = Time.frameCount,
                key = qa.ProgressKey, room = qa.Room, role = qa.Offline ? "Offline" : qa.Action == CampaignQaAction.Join ? "Client" : "Host",
                scene = SceneManager.GetActiveScene().path, seed = qa.SeedLevel.ToString() };
            try { Capture(e, qa); }
            catch (Exception error) when (error is ArgumentException || error is InvalidOperationException)
            { e.ready = false; e.diagnostic = error.Message; }
            Debug.Log("[QA-D058] " + JsonUtility.ToJson(e));
        }
        private static void Need(bool condition, string message)
        { if (!condition) throw new InvalidOperationException(message); }
        private static string S(ulong value) => value.ToString(CultureInfo.InvariantCulture);
        private static void Capture(Evidence e, CampaignQaCommandLine qa)
        {
            var scene = SceneManager.GetActiveScene();
            Need(CampaignFeatureSceneConfig.TryResolve(scene, out var config, out var profile, out var error), error);
            e.profileReady = D058QaContract.ProfileReady(profile);
            Need(e.profileReady, "Perfil completo B7.2 ausente o firmas incompatibles.");
            e.systems = (int)profile.Systems; e.signature = S(profile.Signature);
            e.contentVersion = profile.ContentVersion;
            e.catalogs = string.Join(";", profile.Catalogs.Select(s => s.Id + "=" + S(s.Signature)));
            var scope = config.Runtime;
            Need(scope != null, "El perfil todavía no tiene conductor.");
            e.run = S(scope.RunId); e.epoch = S(scope.WorldEpoch); e.admission = scope.AdmissionOpen;
            var drivers = FindObjectsByType<OfflineSimulationDriver>().Where(d => d.isActiveAndEnabled).ToArray();
            var runners = FindObjectsByType<NetworkRunner>().Where(r => r.IsRunning).ToArray();
            e.offlineDrivers = drivers.Length; e.runners = runners.Length;
            WeaponInventorySnapshot inventory; string cleanDetail = "";
            CampaignData catalog;
            CampaignSnapshot campaign;
            string extras;
            if (qa.Offline)
            {
                Need(drivers.Length == 1 && runners.Length == 0, "Offline requiere un conductor y cero runners.");
                var d = drivers[0];
                Need(d.IsCampaignReady && d.Features == scope && d.Campaign && d.Campaign.IsCampaign, "Offline todavía no está listo en campaña.");
                Need(d.Saves && d.Saves.Session != null && !d.Saves.BlocksGameplay, "Guardado/restauración Offline no listo.");
                var resources = d.GetComponent<OfflineResourceAdapter>();
                var grenade = d.GetComponent<OfflineGrenadeAdapter>();
                var camouflage = d.GetComponent<OfflineCamouflageAdapter>();
                Need(resources && resources.Energy != null && resources.World != null && resources.Budget != null
                    && d.Health != null && d.Equipment != null && grenade && grenade.Runtime != null
                    && camouflage && camouflage.Active, "Faltan reglas Offline B2/B3/B5/B6/B7.");
                catalog = d.Campaign.Data; campaign = d.Campaign.Snapshot;
                inventory = d.Equipment.Snapshot;
                e.authority = e.authorityRules = true;
                e.tick = checked((int)d.SimulationTick);
                e.lives = d.Saves.Session.Run.Lives; e.recovery = d.Saves.Session.Run.Recovery.ToString();
                e.saveRevision = S(d.Saves.Session.ConfirmedRevision); e.station = S(d.Saves.Session.ConfirmedStation);
                var r = resources.Energy.Resources;
                var selection = d.Equipment.SelectionFor(r.Player);
                Need(selection != null, "Selección Offline todavía no enlazada.");
                var sentinels = d.CaptureSentinels();
                Need(sentinels.All(s => s), "Censo Offline con actor nulo.");
                e.actorCount = sentinels.Length;
                e.actorStates = string.Join(";", sentinels.OrderBy(s => s.Id.Value).Select(s => S(s.Id.Value) + ":" + (s.State == SentinelState.Neutralized ? "1" : "0")));
                e.worldClean = !d.Mission.Snapshot.IsCompleted && d.Mission.Snapshot.ActivatedCount == 0
                    && resources.World.Snapshot.Broken == 0 && resources.World.Snapshot.Collected == 0
                    && !grenade.Runtime.GrenadeInFlight && sentinels.All(s => s.State != SentinelState.Neutralized);
                e.players = new[] { new Player { id = checked((int)r.Player.Value), localInput = true, stateAuthority = true,
                    rules = true, ready = d.Life.State == PlayerLifeState.Active, generation = S(d.Life.Generation),
                    resourceGeneration = S(r.Generation), selectionGeneration = S(selection.Selection.Generation),
                    resourceRevision = S(r.Revision), healthRevision = S(d.Health.Snapshot.Revision),
                    selectionRevision = S(selection.Selection.Revision),
                    energy = r.Energy, health = d.Health.Snapshot.Health, weapon = (int)selection.Selection.Weapon, ability = (int)selection.Selection.Ability,
                    camouflage = (int)camouflage.State.Status, camouflageRevision = S(camouflage.State.Revision) } };
                extras = "offline";
            }
            else
            {
                Need(drivers.Length == 0 && runners.Length == 1, "Fusion requiere un runner y cero conductores Offline.");
                var runner = runners[0]; var m = NetMissionState.Current;
                Need(m && m.Object && m.Object.IsValid && m.Runner == runner && m.ProfileCompatible && m.Features == scope,
                    "Misión Fusion no lista/compatible.");
                bool host = qa.Action != CampaignQaAction.Join;
                Need(runner.IsServer == host && m.HasStateAuthority == host, "Autoridad de misión incorrecta.");
                Need(m.FeatureSignature == profile.Signature && m.RunId == scope.RunId && m.WorldEpoch == scope.WorldEpoch,
                    "Cabecera de réplica incompatible.");
                var saves = m.Saves; var resources = m.Resources; var equipment = m.Equipment; var grenade = m.Grenades;
                Need(saves && resources && equipment && grenade && saves.RestoreReady && !saves.BlocksGameplay,
                    "B2/B3/B4/B6 todavía no listos" + (saves ? " (ready=" + saves.RestoreReady + ";recovery=" + saves.Recovery + ";wait=" + saves.ArrivalBlocker + ")." : "."));
                Need(new NetworkBehaviour[] { saves, resources, equipment, grenade }.All(n => n.HasStateAuthority == host),
                    "Autoridad incorrecta en adaptadores.");
                bool rules = resources.World != null && resources.Budget != null && equipment.Rules != null
                    && grenade.Runtime != null && saves.HasLocalSaveSession;
                bool noRules = resources.World == null && resources.Budget == null && equipment.Rules == null
                    && grenade.Runtime == null && !saves.HasLocalSaveSession;
                e.authorityRules = host ? rules : noRules;
                Need(e.authorityRules, "Reglas/escritor ausentes en host o presentes en proxy.");
                Need(resources.ResourceEpoch == scope.WorldEpoch && equipment.EquipmentRun == scope.RunId
                    && equipment.EquipmentEpoch == scope.WorldEpoch && grenade.GrenadeRun == scope.RunId
                    && grenade.GrenadeEpoch == scope.WorldEpoch, "Épocas de recursos/equipo/granada no convergen.");
                var adapter = FusionCampaignAdapter.ForRunner(runner);
                Need(adapter && adapter.IsActive, "Fusion no está en el flujo de campaña.");
                catalog = adapter.Data; campaign = adapter.Snapshot;
                inventory = equipment.Snapshot;
                var actors = NetPlayer.All.Where(p => p && p.Object && p.Object.IsValid && p.Runner == runner)
                    .OrderBy(p => p.Object.InputAuthority.PlayerId).ToArray();
                Need(actors.Length > 0 && actors.Length <= 2, "Censo de jugadores inválido.");
                e.players = actors.Select(p => CapturePlayer(p, m, host)).ToArray();
                var sentinels = NetSentinel.All.Where(s => s && s.GetComponent<NetSentinel>().Runner == runner)
                    .Select(s => s.GetComponent<NetSentinel>()).ToArray();
                Need(sentinels.All(s => s.Object && s.Object.IsValid && s.HasStateAuthority == host), "Autoridad de actor incorrecta.");
                e.actorCount = sentinels.Length;
                e.actorStates = string.Join(";", sentinels.OrderBy(s => s.CatalogId).Select(s => s.CatalogId + ":" + (s.Neutralized ? "1" : "0")));
                // Al entrar en N2/N3 los jefes de los niveles anteriores ya constan derrotados (importación/transición).
                int priorBosses = (1 << Math.Max(0, (int)campaign.Current.Id - 1)) - 1;
                e.worldClean = !m.Completed && !m.FirstActivated && !m.SecondActivated && m.MilestoneMask == 0
                    && m.DefeatedBossMask == priorBosses && resources.BrokenMask == 0 && resources.CollectedMask == 0
                    && grenade.FlightGeneration == 0 && sentinels.All(s => !s.Neutralized);
                cleanDetail = " [completed=" + m.Completed + ";first=" + m.FirstActivated + ";second=" + m.SecondActivated
                    + ";milestones=" + m.MilestoneMask + ";bosses=" + m.DefeatedBossMask + ";broken=" + resources.BrokenMask
                    + ";collected=" + resources.CollectedMask + ";flight=" + grenade.FlightGeneration + "]";
                Need(e.players.Count(p => p.localInput) == 1, "InputAuthority local no es única.");
                e.authority = host; e.tick = runner.Tick.Raw;
                e.lives = saves.TeamLives; e.recovery = saves.Recovery.ToString();
                e.saveRevision = S(saves.ConfirmedRevision); e.station = S(saves.StationId);
                extras = string.Join("/", S(resources.BrokenMask), S(resources.CollectedMask), S(grenade.FlightGeneration),
                    S(grenade.PartsRevision), S(m.ProgressionRevision), S(m.TrapArmedMask));
                Need(m.GrantedAbilities == scope.Permissions.Granted, "Permisos proyectados no coinciden con la réplica.");
            }
            e.catalogReady = catalog && D058QaContract.CatalogReady(catalog, catalog.name, catalog.NetworkContentVersion);
            Need(e.catalogReady, "Se requiere el catálogo Campana_D058 completo B7.2.");
            e.catalog = catalog.name; e.networkVersion = catalog.NetworkContentVersion;
            e.level = campaign.Current.Id.ToString(); e.phase = campaign.State.ToString();
            Need(e.scene == D058QaContract.ScenePath(campaign.Current.Id) && campaign.IsValid
                && CampaignActionContext.RunKey(campaign.RunId) == scope.RunId, "Escena o identidad de campaña incorrecta.");
            var energy = EnergySceneConfig.FindFor(scene);
            Need(energy && energy.Catalog.Level == campaign.Current.Id, "Catálogo energético de otro nivel.");
            CamouflageSceneConfig.ResolveFor(scene, profile);
            e.initial = D058QaContract.InitialInventory(inventory)
                && scope.Permissions.Granted == D058QaContract.InitialPermissions(campaign.Current.Id)
                && e.worldClean && e.actorCount == (campaign.Current.Id == LevelId.N1 ? 4 /* D-062: Centinela_Emboscada */ : campaign.Current.Id == LevelId.N2 ? 6 /* D-062 */ : 5 /* D-062 */)
                && e.lives == 3 && e.players.All(p => p.ready && p.energy == energy.Settings.Initial && p.health == 100
                    && p.weapon == (int)WeaponKind.Base && p.ability == (int)AbilityKind.None && p.camouflage == (int)CamouflageStatus.Outside);
            Need(e.initial, "Estado inicial distinto al contrato (permisos, partes, salud, energía, vidas o selección)." + cleanDetail);
            e.inventory = Convert.ToBase64String(WeaponInventoryCodec.Encode(EquipmentSceneConfig.FindFor(scene).Catalog, inventory));
            // Proyección canónica completa de los campos observados; no usa conteos de piezas como igualdad.
            e.shared = string.Join("|", e.run, e.epoch, e.signature, e.level, e.phase, e.recovery, e.lives, e.inventory,
                e.saveRevision, e.station, (int)scope.Permissions.Granted, extras, e.actorStates,
                string.Join(";", e.players.Select(p => string.Join("/", p.id, p.generation, p.resourceGeneration, p.selectionGeneration, p.resourceRevision, p.healthRevision,
                    p.selectionRevision, p.energy.ToString("R", CultureInfo.InvariantCulture), p.health.ToString("R", CultureInfo.InvariantCulture),
                    p.weapon, p.ability, p.camouflage))));
            e.ready = e.admission && e.phase == "Playing" && e.recovery == "Playing";
        }
        private static Player CapturePlayer(NetPlayer p, NetMissionState mission, bool host)
        {
            var life = p.GetComponent<NetLife>(); var r = p.GetComponent<NetPlayerResources>(); var selection = p.GetComponent<NetPlayerEquipment>();
            Need(life && r && selection && p.CampaignReady && life.HealthEnabled && life.LifeGeneration > 0,
                "Avatar incompleto/no preparado.");
            Need(new NetworkBehaviour[] { p, life, r, selection }.All(n => n.HasStateAuthority == host), "Autoridad de avatar incorrecta.");
            Need((life.HealthRules != null) == host && r.ResourceEpoch == mission.WorldEpoch
                && r.ResourceGeneration > 0 && r.Resources.Generation == r.ResourceGeneration
                && r.Resources.Revision == r.ResourceRevision && r.Resources.Energy == r.Energy
                && r.Resources.Health == life.Health && r.Weapon == selection.Weapon
                && r.Selection == (selection.Ability == AbilityKind.None ? AbilityKind.BaseShot : selection.Ability)
                && selection.SelectionRun == mission.RunId && selection.SelectionEpoch == mission.WorldEpoch
                && selection.SelectionGeneration == r.ResourceGeneration
                && selection.Selection.Generation == selection.SelectionGeneration && selection.Selection.Revision == selection.SelectionRevision,
                "Reglas/recursos/selección del avatar no convergen.");
            var camouflage = p.GetComponents<MonoBehaviour>().OfType<ID058QaCamouflageDiagnostics>().ToArray();
            Need(camouflage.Length == 1, "B7net sin un ID058QaCamouflageDiagnostics por avatar; SIN EVIDENCIA.");
            var c = camouflage[0];
            Need(c.QaCamouflageReady && c.QaCamouflageAuthority == host && c.QaCamouflageHasRules == host
                && c.QaCamouflageRun == mission.RunId && c.QaCamouflageEpoch == mission.WorldEpoch,
                "Camuflaje de avatar no listo o con autoridad/época incorrecta.");
            return new Player { id = p.Object.InputAuthority.PlayerId, localInput = p.HasInputAuthority,
                stateAuthority = p.HasStateAuthority, rules = life.HealthRules != null,
                ready = !life.IsDowned && !life.RespawnBlocked, generation = S((ulong)life.LifeGeneration),
                resourceGeneration = S(r.ResourceGeneration), selectionGeneration = S(selection.SelectionGeneration),
                resourceRevision = S(r.ResourceRevision), healthRevision = S(life.HealthRevision), selectionRevision = S(selection.SelectionRevision),
                health = life.Health, energy = r.Energy, weapon = (int)selection.Weapon, ability = (int)selection.Ability,
                camouflage = (int)c.QaCamouflageStatus, camouflageRevision = S(c.QaCamouflageRevision) };
        }
    }
}
