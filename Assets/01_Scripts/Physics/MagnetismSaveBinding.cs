using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Identidades de contenido del receptor; el adaptador resuelve la caja viva Offline/Fusion.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismSaveBinding : MonoBehaviour, ICampaignMechanismPersistence
    {
        [Serializable] public sealed class Item { public ulong Id; public MagnetismBody Template; }
        [SerializeField] private ulong _mechanismId, _poseId;
        [SerializeField] private Item[] _items = Array.Empty<Item>();
        [SerializeField] private Transform _capturedPose;
        [SerializeField] private MagneticPolarity _capturedPolarity = MagneticPolarity.Negative;
        private MagnetismSimulation _simulation;
        private Func<MagnetismBody, MagnetismBody> _resolve;
        public ulong PersistentMechanismId => _mechanismId;
        public bool MatchesPose(ulong poseId, Vector3 position, Vector3 euler)
            => _capturedPose && poseId == _poseId && Vector3.Distance(position, _capturedPose.position) <= .001f
                && Quaternion.Angle(Quaternion.Euler(euler), _capturedPose.rotation) <= .1f;
        private CampaignMechanismState Canonical(ulong item) => new CampaignMechanismState(_mechanismId, 1, item,
            (int)_capturedPolarity, _poseId);
        public void Bind(MagnetismSimulation simulation, Func<MagnetismBody, MagnetismBody> resolve)
        {
            var ids = new System.Collections.Generic.HashSet<ulong>(); var bodies = new System.Collections.Generic.HashSet<MagnetismBody>();
            if (_items.Length == 0 || !_capturedPose || !MagnetismRules.IsSign(_capturedPolarity))
                throw new ArgumentException("Receptor persistente sin piezas/pose/polaridad.");
            foreach (var item in _items)
                if (item == null || item.Id == 0 || !item.Template || !ids.Add(item.Id) || !bodies.Add(item.Template))
                    throw new ArgumentException("Pieza persistente ausente o repetida.");
            _simulation = simulation; _resolve = resolve;
        }
        public bool TryCapture(out CampaignMechanismState state)
        {
            state = default;
            if (_simulation == null) return false;
            foreach (var item in _items)
            {
                var body = _resolve?.Invoke(item.Template);
                if (!body || !_simulation.IsCaptured(body, _capturedPolarity)) continue;
                state = Canonical(item.Id); return true;
            }
            return false;
        }
        public bool CanRestore(CampaignMechanismState state)
        {
            if (_simulation == null || !_capturedPose) return false;
            foreach (var item in _items)
            {
                var body = _resolve?.Invoke(item.Template);
                if (body && state.Matches(Canonical(item.Id)))
                    return _simulation.CanRestoreCapture(body, new Pose(_capturedPose.position, _capturedPose.rotation));
            }
            return false;
        }
        public void Restore(CampaignMechanismState state)
        {
            if (!CanRestore(state)) throw new InvalidOperationException("Receptor canónico no preparado.");
            foreach (var item in _items)
                if (item.Id == state.ItemId)
                    _simulation.RestoreCapture(_resolve(item.Template), _capturedPolarity, new Pose(_capturedPose.position, _capturedPose.rotation));
        }
    }
}
