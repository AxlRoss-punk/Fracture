using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Physics
{
    /// <summary>Prop estático de escena. Solo la autoridad consume la evidencia; la rotura no llama a enemigos.</summary>
    [DisallowMultipleComponent]
    public sealed class BreakableProp : MonoBehaviour, IBreakableShotTarget
    {
        [SerializeField] private GameObject _intact;
        [SerializeField] private ulong _catalogId;
        public EntityId CatalogId => new EntityId(_catalogId);
        private EntityId _id;
        private ulong _epoch;
        private Func<CampaignActionContext, bool> _shot;
        private Func<EntityId, ulong, float, bool> _impact;
        private float _pendingImpulse;
        private BreakableRules _rules;
        private float _threshold;
        public bool IsConfigured => CatalogId.IsValid && _intact && _intact != gameObject && _intact.transform.IsChildOf(transform)
            && _intact.GetComponentInChildren<Collider>(true) && !_intact.GetComponentInChildren<Collider>(true).isTrigger
            && GetComponent<Rigidbody>() && GetComponent<Rigidbody>().isKinematic;
        public void Bind(EntityId id, ulong epoch, Func<CampaignActionContext, bool> shot, Func<EntityId, ulong, float, bool> impact,
            float threshold = 0)
        {
            if ((shot != null || impact != null) && id != CatalogId) throw new ArgumentException("Frágil enlazado con otra identidad.");
            _id = id; _epoch = epoch; _shot = shot; _impact = impact; _pendingImpulse = 0; _threshold = threshold;
            _rules = threshold > 0 ? new BreakableRules(threshold) : null;
        }
        public bool TryBaseShot(in CampaignActionContext context)
        {
            if (!isActiveAndEnabled || _shot == null || _rules == null || !_rules.CanBreak(true, 0)
                || !_shot(new CampaignActionContext(context.RunId, context.WorldEpoch, context.Command, _id, 1))) return false;
            _rules.TryBreak(true, 0); return true;
        }
        private void OnCollisionEnter(Collision collision)
        {
            if (_impact == null || !collision.rigidbody) return;
            float impulse = collision.impulse.magnitude;
            if (float.IsFinite(impulse)) _pendingImpulse = Math.Max(_pendingImpulse, impulse);
        }
        public void ConsumeImpact()
        {
            float impulse = _pendingImpulse; _pendingImpulse = 0;
            if (_rules != null && _rules.CanBreak(false, impulse) && (_impact?.Invoke(_id, _epoch, impulse) ?? false)) _rules.TryBreak(false, impulse);
        }
        public void Present(bool broken)
        {
            if (_rules != null)
            {
                if (broken) _rules.TryBreak(true, 0);
                else if (_rules.Broken) _rules = new BreakableRules(_threshold);
            }
            if (_intact) _intact.SetActive(!broken);
        }
    }
}
