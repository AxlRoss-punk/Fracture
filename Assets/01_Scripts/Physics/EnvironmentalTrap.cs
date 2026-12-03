using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    [DisallowMultipleComponent]
    public sealed class EnvironmentalTrap : MonoBehaviour, IPressInteractable, ICampaignActionTarget
    {
        [SerializeField] private ulong _id;
        [SerializeField] private ManipulableBody _weightTemplate;
        [SerializeField] private Transform _armedPose;
        [SerializeField] private BoxCollider _clearance;
        [SerializeField] private LayerMask _occupants = ~0;
        private ManipulableBody _weight;
        private Rigidbody _body;
        private EnvironmentalTrapRules _rules;
        private Func<bool> _admission;
        private readonly Collider[] _overlaps = new Collider[64];
        private bool _replicaArmed = true;
        private ulong _replicaGeneration;
        public ManipulableBody WeightTemplate => _weightTemplate;
        public ObjectiveId Id => new ObjectiveId(_id);
        public EntityId ActionTargetId => new EntityId(_id);
        public ulong ActionTargetGeneration => _rules?.Generation ?? _replicaGeneration;
        public bool Armed => _rules?.Armed ?? _replicaArmed;
        public string DisplayName => Armed ? "Liberar peso" : "Rearmar peso (despeja la posición)";
        public bool IsConfigured => _id != 0 && _id <= int.MaxValue && _weightTemplate && _armedPose && _clearance && _clearance.isTrigger
            && _clearance.enabled && _occupants.value != 0 && _weightTemplate.gameObject.scene == gameObject.scene
            && _armedPose.gameObject.scene == gameObject.scene && _clearance.gameObject.scene == gameObject.scene;
        public void BindAuthority(ulong run, ulong epoch, ManipulableBody weight, Func<bool> admission)
        {
            if (!IsConfigured || !weight || !weight.TryGetComponent(out _body)) throw new ArgumentException("Montaje de trampa incompleto.");
            _weight = weight; _admission = admission; _rules = new EnvironmentalTrapRules(run, epoch, ActionTargetId);
            Arm();
        }
        public void Present(bool armed, ulong generation)
        { if (_rules == null) { _replicaArmed = armed; _replicaGeneration = generation; } }
        public void ReleaseAuthority() { _rules = null; _admission = null; _weight = null; _body = null; _replicaGeneration = 0; }
        public ObjectiveSnapshot GetState(PlayerId player) => new ObjectiveSnapshot(Id, false, 0f);
        public InteractionResult TryInteract(in ValidatedInteraction interaction)
        {
            if (_rules == null || !_body || !_weight || !_weight.isActiveAndEnabled) return new InteractionResult(Id, InteractionReason.Obsolete);
            var reason = _rules.TryActivate(interaction, _admission != null && _admission(), Armed || PoseFree());
            if (reason == InteractionReason.Activated)
            {
                if (Armed) Arm();
                else { _weight.RestoreGravity(); _body.isKinematic = false; _body.useGravity = true; _body.WakeUp(); }
            }
            return new InteractionResult(Id, reason);
        }
        private void Arm()
        {
            _weight.RestoreGravity();
            if (!_body.isKinematic) _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            _body.useGravity = true; _body.isKinematic = true;
            _body.position = _armedPose.position; _body.rotation = _armedPose.rotation;
            _weight.transform.SetPositionAndRotation(_armedPose.position, _armedPose.rotation);
        }
        private bool PoseFree()
        {
            Vector3 scale = _clearance.transform.lossyScale;
            int count = UnityEngine.Physics.OverlapBoxNonAlloc(_clearance.transform.TransformPoint(_clearance.center),
                Vector3.Scale(_clearance.size * .5f, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))),
                _overlaps, _clearance.transform.rotation, _occupants, QueryTriggerInteraction.Ignore);
            if (count == _overlaps.Length) return false;
            for (int i = 0; i < count; ++i) if (_overlaps[i].attachedRigidbody != _body) return false;
            return true;
        }
        public void CancelInteraction(PlayerId player, ulong generation) => _rules?.Release(player);
    }
}
