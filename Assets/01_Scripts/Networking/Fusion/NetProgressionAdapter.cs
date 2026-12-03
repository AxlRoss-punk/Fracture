using System;
using System.Collections.Generic;
using Fracture.AI;
using Fracture.Contracts;
using Fracture.Gameplay;
using Fracture.Missions;
using Fracture.Physics;
using Fusion;
using UnityEngine;

namespace Fracture.Networking.FusionAdapter
{
    /// <summary>Adaptador del coordinador existente. No posee Update ni otro escritor de física.</summary>
    public sealed class NetProgressionAdapter : IDisposable
    {
        private readonly NetMissionState _owner;
        private readonly CampaignRuntimePorts _scope;
        private readonly BossUnlockSceneConfig _config;
        private readonly BossUnlockEntry[] _catalog;
        private readonly EnvironmentalTrap[] _traps;
        private readonly Dictionary<SentinelController, Action<SentinelNeutralized>> _sentinels = new Dictionary<SentinelController, Action<SentinelNeutralized>>();
        private readonly Dictionary<EnvironmentalTrap, ManipulableBody> _weights = new Dictionary<EnvironmentalTrap, ManipulableBody>();
        private readonly List<NetworkObject> _objects = new List<NetworkObject>();
        private readonly BossProgressionCarry _carry;
        private readonly BossProgressionReplica _replica;
        private BossUnlockRules _rules;
        public NetProgressionAdapter(NetMissionState owner, BossProgressionCarry carry)
        {
            _owner = owner; _scope = owner.Features; _carry = carry;
            var scene = NetMissionWorld.Instance.gameObject.scene;
            _config = BossUnlockSceneConfig.FindFor(scene);
            var shot = BaseShotSceneConfig.FindFor(scene);
            if (!_config || !shot) throw new ArgumentException("Falta configuración B1 de jefes o disparo inicial.");
            var settings = shot.Settings; var world = shot.World;
            _traps = EnvironmentalTrapSceneConfig.CaptureFor(scene, _config.Level);
            _catalog = _config.Capture();
            var layout = NetPhysicsWorld.Instance ? NetPhysicsWorld.Instance.Layout : null;
            bool found = false;
            if (layout)
                for (int i = 0; i < layout.SentinelCount; ++i)
                    if (layout.TryGetSentinel(i, out var actor))
                        foreach (var row in _catalog)
                            if (row.Level == _config.Level && row.Actor == actor.Id)
                            {
                                bool guardian = _config.Level == LevelId.N2;
                                if (!actor.Data || (actor.Kind == SentinelKind.Guardian) != guardian
                                    || (guardian && actor.Data.ActivationPolicy != SentinelActivationPolicy.AtStart))
                                    throw new ArgumentException("El jefe D-058 necesita su perfil correcto; el Guardián debe usar AtStart.");
                                found = true;
                            }
            if (!found) throw new ArgumentException("El jefe configurado no está en el catálogo Fusion.");
            if (owner.HasStateAuthority)
            {
                _rules = new BossUnlockRules(_catalog, _scope.RunId, _scope.WorldEpoch, carry.Enter(_scope.RunId, _config.Level));
                _rules.ProgressionChanged += OnProgression;
                _config.Bind(_rules); _scope.BindPermissions(_rules); _scope.WorldInvalidated += OnInvalidated;
                OnProgression(_rules.Progression); SyncWorld();
            }
            else
            {
                _replica = new BossProgressionReplica(_catalog); _config.Bind(_replica); _scope.BindPermissions(_replica);
            }
        }
        private void OnProgression(BossProgressionSnapshot snapshot)
        {
            _carry.Observe(snapshot);
            _owner.ProgressionWorldEpoch = snapshot.WorldEpoch;
            _owner.DefeatedBossMask = snapshot.DefeatedMask; _owner.GrantedAbilities = snapshot.Permissions.Granted;
            _owner.ProgressionRevision = snapshot.Permissions.Revision; _owner.UnlockOrigin = snapshot.Permissions.Origin.Value;
        }
        public void SyncWorld()
        {
            if (!_owner.HasStateAuthority || !_scope.AdmissionOpen) return;
            if (_rules.Progression.WorldEpoch != _scope.WorldEpoch)
                _rules.Restore(_scope.WorldEpoch, _carry.Enter(_scope.RunId, _config.Level));
            foreach (var sentinel in NetSentinel.All)
            {
                if (!sentinel || !sentinel.isActiveAndEnabled || _sentinels.ContainsKey(sentinel)) continue;
                var net = sentinel.GetComponent<NetSentinel>();
                if (!net || net.Runner != _owner.Runner) continue;
                sentinel.ConfigureCampaignStun(_scope.RunId, _scope.WorldEpoch);
                ulong run = _scope.RunId, epoch = _scope.WorldEpoch;
                Action<SentinelNeutralized> handler = evidence => { if (_scope.AdmissionOpen) _rules.AcceptNeutralization(_config.Level, evidence, run, epoch); };
                sentinel.Neutralized += handler; _sentinels.Add(sentinel, handler);
            }
            if (_traps.Length == 0) return;
            var layout = NetPhysicsWorld.Instance ? NetPhysicsWorld.Instance.Layout : null;
            if (!layout) throw new ArgumentException("Trampas sin catálogo de cuerpos Fusion.");
            _objects.Clear(); _owner.Runner.GetAllNetworkObjects(_objects);
            foreach (var trap in _traps)
            {
                if (_weights.TryGetValue(trap, out var bound) && bound && bound.gameObject.activeInHierarchy) continue;
                int catalogId = layout.BodyCatalogId(trap.WeightTemplate);
                if (catalogId == 0) throw new ArgumentException("Peso de trampa ausente del catálogo Fusion.");
                foreach (var obj in _objects)
                {
                    if (!obj || !obj.IsValid || !obj.HasStateAuthority) continue;
                    var candidate = obj.GetComponent<NetManipulableBody>();
                    if (!candidate || candidate.CatalogId != catalogId) continue;
                    var body = candidate.GetComponent<ManipulableBody>();
                    trap.BindAuthority(_scope.RunId, _scope.WorldEpoch, body, () => _scope.AdmissionOpen);
                    _weights[trap] = body; break;
                }
            }
            _objects.Clear(); PublishTraps();
        }
        public void PublishTraps()
        {
            byte armed = 0;
            for (int i = 0; i < _traps.Length; ++i)
            { if (_traps[i].Armed) armed |= (byte)(1 << i); _owner.TrapGenerations.Set(i, _traps[i].ActionTargetGeneration); }
            _owner.TrapArmedMask = armed;
        }
        public bool Present()
        {
            if (_replica == null) return true;
            if (_owner.ProgressionWorldEpoch != _owner.WorldEpoch) return true;
            if (!_replica.Apply(_owner.RunId, _owner.WorldEpoch, _owner.DefeatedBossMask, _owner.GrantedAbilities,
                _owner.ProgressionRevision, new Fracture.Contracts.EntityId(_owner.UnlockOrigin))) return false;
            for (int i = 0; i < _traps.Length; ++i) _traps[i].Present((_owner.TrapArmedMask & (1 << i)) != 0, _owner.TrapGenerations[i]);
            return true;
        }
        private void OnInvalidated(ulong epoch)
        {
            UnbindWorld(); _owner.ProgressionWorldEpoch = 0;
        }
        public void RestoreProgression(byte defeated)
        {
            if (!_owner.HasStateAuthority || _scope.AdmissionOpen || _scope.WorldEpoch <= _rules.Progression.WorldEpoch)
                throw new InvalidOperationException("Restaurar progresión requiere una época nueva con admisión cerrada en el host.");
            UnbindWorld();
            _rules.ProgressionChanged -= OnProgression;
            _rules = new BossUnlockRules(_catalog, _scope.RunId, _scope.WorldEpoch, defeated);
            _rules.ProgressionChanged += OnProgression; _config.Bind(_rules); _scope.BindPermissions(_rules); OnProgression(_rules.Progression);
        }
        private void UnbindWorld()
        {
            foreach (var pair in _sentinels) if (pair.Key) pair.Key.Neutralized -= pair.Value;
            _sentinels.Clear(); _weights.Clear();
            foreach (var trap in _traps) if (trap) trap.ReleaseAuthority();
        }
        public void Dispose()
        {
            UnbindWorld();
            if (_rules != null) _rules.ProgressionChanged -= OnProgression;
            _scope.WorldInvalidated -= OnInvalidated;
            if (_scope.AdmissionOpen) _scope.BindPermissions(null);
            if (_config) _config.Bind(null);
        }
    }
}
