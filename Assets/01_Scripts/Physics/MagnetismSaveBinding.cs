using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Physics
{
    /// <summary>Identidades de contenido del receptor; el adaptador resuelve la caja viva Offline/Fusion.</summary>
    [DisallowMultipleComponent]
    public sealed class MagnetismSaveBinding : MonoBehaviour, ICampaignMechanismPersistence
    {
        [SerializeField] private ulong _mechanismId, _itemId, _poseId;
        [SerializeField] private MagnetismBody _bodyTemplate;
        [SerializeField] private Transform _capturedPose;
        [SerializeField] private MagneticPolarity _capturedPolarity = MagneticPolarity.Negative;
        private MagnetismSimulation _simulation;
        private Func<MagnetismBody> _body;
        public ulong PersistentMechanismId => _mechanismId;
        public MagnetismBody BodyTemplate => _bodyTemplate;
        public bool MatchesPose(ulong poseId, Vector3 position, Vector3 euler)
            => _capturedPose && poseId == _poseId && Vector3.Distance(position, _capturedPose.position) <= .001f
                && Quaternion.Angle(Quaternion.Euler(euler), _capturedPose.rotation) <= .1f;
        private CampaignMechanismState Canonical => new CampaignMechanismState(_mechanismId, 1, _itemId,
            (int)_capturedPolarity, _poseId);
        public void Bind(MagnetismSimulation simulation, Func<MagnetismBody> body)
        { _simulation = simulation; _body = body; }
        public bool TryCapture(out CampaignMechanismState state)
        {
            state = default;
            var body = _body?.Invoke();
            if (_simulation == null || !body || !_simulation.IsCaptured(body, _capturedPolarity)) return false;
            state = Canonical; return true;
        }
        public bool CanRestore(CampaignMechanismState state)
        {
            var body = _body?.Invoke();
            return _simulation != null && body && _capturedPose && state.Matches(Canonical)
                && _simulation.CanRestoreCapture(body, new Pose(_capturedPose.position, _capturedPose.rotation));
        }
        public void Restore(CampaignMechanismState state)
        {
            if (!CanRestore(state)) throw new InvalidOperationException("Receptor canónico no preparado.");
            _simulation.RestoreCapture(_body(), _capturedPolarity, new Pose(_capturedPose.position, _capturedPose.rotation));
        }
    }
}
