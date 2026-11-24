using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [CreateAssetMenu(menuName = "Fracture/Mission Data")]
    public sealed class MissionData : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _holdDuration = 1f;
        [SerializeField] private ObjectiveId _firstObjective = new ObjectiveId(1);
        [SerializeField] private ObjectiveId _secondObjective = new ObjectiveId(2);
        [Tooltip("A8: vacío conserva las dos ranuras originales. De 1 a 8 hitos permanentes por fuente autoritativa.")]
        [SerializeField] private MissionMilestone[] _milestones = new MissionMilestone[0];
        public bool UsesCollection => _milestones != null && _milestones.Length > 0;
        public MissionMilestone[] Milestones => _milestones == null ? System.Array.Empty<MissionMilestone>() : (MissionMilestone[])_milestones.Clone();
        public float HoldDuration => _holdDuration;
        public ObjectiveId FirstObjective => _firstObjective;
        public ObjectiveId SecondObjective => _secondObjective;
        public bool IsValid => UsesCollection ? MissionMilestone.IsValid(_milestones) : !float.IsNaN(_holdDuration) && !float.IsInfinity(_holdDuration)
            && _holdDuration >= 0f && _firstObjective.IsValid && _secondObjective.IsValid
            && _firstObjective != _secondObjective;
    }
}
