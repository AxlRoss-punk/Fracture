using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fracture.Gameplay
{
    /// <summary>Contenido compartido y proveedor B4; el adaptador activo enlaza una sola autoridad.</summary>
    [DisallowMultipleComponent]
    public sealed class GrenadeSceneConfig : MonoBehaviour, ICampaignSaveTransientState
    {
        [Serializable] public sealed class Segment { public int Id; public BoxCollider Volume; }
        /// <summary>La puerta está abierta cuando su colisionador bloqueante (p. ej. ExitGate._barrier) está desactivado.</summary>
        [Serializable] public sealed class Gate { public ulong Id; public Collider Barrier; }
        [SerializeField] private GrenadeData _data;
        [SerializeField] private PartRecoveryData _recovery;
        [SerializeField] private LevelId _level;
        [SerializeField] private Segment[] _segments = Array.Empty<Segment>();
        [SerializeField] private Gate[] _gates = Array.Empty<Gate>();
        [SerializeField] private GameObject _visualPrefab;
        [SerializeField] private LayerMask _collisionLayers = ~0;
        [SerializeField] private Bounds _playableBounds = new Bounds(Vector3.zero, new Vector3(100, 100, 100));
        private GrenadeRuntime _runtime;
        private GameObject _visual;
        private readonly HashSet<ulong> _waiting = new HashSet<ulong>();
        public GrenadeSettings Settings => _data.Capture();
        public PartRecoveryData Recovery => _recovery;
        public LevelId Level => _level;
        public int CollisionLayers => _collisionLayers;
        public Bounds PlayableBounds => _playableBounds;
        public bool GrenadeInFlight => _runtime?.GrenadeInFlight ?? false;
        public void Bind(GrenadeRuntime runtime)
        { if (_runtime != null && runtime != null && _runtime != runtime) throw new InvalidOperationException("Dos autoridades B6."); _runtime = runtime; }
        public CampaignPartRecovery[] CapturePartRecoveries() => _runtime?.CapturePartRecoveries()
            ?? throw new InvalidOperationException("B6 aún sin autoridad.");
        public void RestorePartRecoveries(CampaignPartRecovery[] recoveries)
        { if (_runtime == null) throw new InvalidOperationException("B6 aún sin autoridad."); _runtime.RestorePartRecoveries(recoveries); _waiting.Clear(); }
        public static ulong Signature(GrenadeData data, PartRecoveryData recovery, ulong previous = 14695981039346656037UL)
        { if (!data || !recovery) throw new ArgumentException("B6 sin datos."); return recovery.CombineSignature(data.CombineSignature(previous)); }
        public void Validate(CampaignFeatureProfile profile)
        {
            ulong signature = Signature(_data, _recovery); bool signed = false;
            foreach (var s in profile.Catalogs) if (s.Id == "grenades") signed = s.Signature == signature;
            if (!signed || !profile.Uses(CampaignSystems.Equipment | CampaignSystems.ManualSaves | CampaignSystems.Grenades)
                || !_visualPrefab || _visualPrefab.GetComponentInChildren<Collider>(true) || _visualPrefab.GetComponentInChildren<Rigidbody>(true)
                || _playableBounds.size.x <= 0 || _playableBounds.size.y <= 0 || _playableBounds.size.z <= 0 || _collisionLayers.value == 0)
                throw new ArgumentException("B6 requiere firma, B3/B4, prefab puramente visual y volumen jugable.");
            var ids = new HashSet<int>();
            foreach (var s in _segments)
                // El volumen solo aporta geometría (SegmentAt): puede estar desactivado para no interferir con rayos ni triggers.
                if (s == null || s.Id <= 0 || !ids.Add(s.Id) || !s.Volume
                    || !s.Volume.isTrigger || s.Volume.gameObject.scene != gameObject.scene)
                    throw new ArgumentException("Segmento accesible B6 inválido.");
            if (ids.Count == 0) throw new ArgumentException("B6 sin segmentos accesibles.");
            var gates = new HashSet<ulong>();
            foreach (var g in _gates)
                if (g == null || g.Id == 0 || !gates.Add(g.Id) || !g.Barrier || g.Barrier.isTrigger || g.Barrier.gameObject.scene != gameObject.scene)
                    throw new ArgumentException("Puerta B6 inválida.");
            var banks = _recovery.Capture();
            foreach (var segment in _segments) for (ulong p = 1; p <= 3; ++p)
            {
                ulong part = (ulong)(int)_level * 1000 + p; int safe = 0;
                foreach (var b in banks) if (b.Part == part && b.Segment == segment.Id && b.RequiredGate == 0) ++safe;
                if (safe < 3) throw new ArgumentException("Faltan tres bancos seguros por parte y lado accesible.");
            }
        }
        public int SegmentAt(Vector3 position)
        {
            int id = 0;
            foreach (var s in _segments)
            {
                var local = s.Volume.transform.InverseTransformPoint(position) - s.Volume.center; var half = s.Volume.size * .5f;
                if (Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z)
                { if (id != 0) return 0; id = s.Id; }
            }
            return id;
        }
        public bool GateOpen(ulong id)
        { foreach (var g in _gates) if (g.Id == id) return g.Barrier && !(g.Barrier.enabled && g.Barrier.gameObject.activeInHierarchy); return false; }
        public ushort PresentParts(WeaponInventorySnapshot inventory, WeaponPartPickup[] parts, bool admitted, ushort? authorityMask = null)
        {
            ushort mask = 0; var rows = inventory.Parts;
            for (int i = 0; i < rows.Length; ++i) foreach (var part in parts)
            {
                var row = rows[i];
                if (row.Id != part.ActionTargetId.Value) continue;
                PartRecoveryData.Bank bank = null;
                foreach (var candidate in _recovery.Banks) if (candidate.Part == row.Id && candidate.Location == row.LocationId) { bank = candidate; break; }
                if (bank == null) throw new ArgumentException("Ubicación de parte sin banco B6.");
                bool free = !authorityMask.HasValue || (authorityMask.Value & (1 << i)) != 0;
                if (row.State == WeaponPartState.Available && part.transform.position != bank.Position)
                {
                    // El banco está a ras de suelo (pivote en la base): la esfera se eleva para no contar el propio suelo.
                    var clearance = bank.Position + Vector3.up * (_recovery.ClearanceRadius + .05f);
                    if (!authorityMask.HasValue) foreach (var collider in UnityEngine.Physics.OverlapSphere(clearance, _recovery.ClearanceRadius, _collisionLayers, QueryTriggerInteraction.Ignore))
                        if (!collider.transform.IsChildOf(part.transform)) { free = false; break; }
                    if (free) part.transform.position = bank.Position;
                }
                if (!free) _waiting.Add(row.Id); else _waiting.Remove(row.Id);
                if (free) mask |= (ushort)(1 << i);
                part.Present(row, admitted && free);
            }
            return mask;
        }
        public bool RecoveryWaiting => _waiting.Count > 0;
        private ulong _shownFlight;
        private Vector3 _shownFlightPosition;
        /// <summary>D-069b: cuando acaba un vuelo que se estaba mostrando, suena la detonación en su último punto.
        /// Lo llaman igual el adaptador individual y el de Fusion, así que suena igual en 1P y en 2P.</summary>
        public static bool EndsFlight(ulong shown, in GrenadeFlight next) => shown != 0 && next.Generation != shown;
        /// <summary>D-069b: fin de un vuelo mostrado, con su último punto. El sonido lo pone la composición (1P/2P).</summary>
        public static event Action<Vector3> FlightEnded;
        /// <summary>D-069b: desenlace del adaptador (reinicio, cierre): oculta el vuelo sin detonación.</summary>
        public void ClearFlight() { _shownFlight = 0; PresentFlight(default); }
        public void PresentFlight(GrenadeFlight flight)
        {
            if (EndsFlight(_shownFlight, flight)) FlightEnded?.Invoke(_shownFlightPosition);
            _shownFlight = flight.Generation; if (flight.Active) _shownFlightPosition = flight.Position;
            if (!_visual && flight.Active) _visual = Instantiate(_visualPrefab);
            if (!_visual) return;
            _visual.SetActive(flight.Active); if (flight.Active) _visual.transform.position = flight.Position;
        }
        private void OnDestroy() { if (_visual) Destroy(_visual); }
        public static GrenadeSceneConfig FindFor(Scene scene)
        {
            GrenadeSceneConfig result = null;
            foreach (var root in scene.GetRootGameObjects()) foreach (var c in root.GetComponentsInChildren<GrenadeSceneConfig>(true))
            { if (result || !c.isActiveAndEnabled) throw new ArgumentException("Se requiere una GrenadeSceneConfig activa."); result = c; }
            return result;
        }
    }
}
