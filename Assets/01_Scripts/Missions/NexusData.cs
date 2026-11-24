using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    [CreateAssetMenu(menuName = "Fracture/Misiones/NEXUS N3")]
    public sealed class NexusData : ScriptableObject
    {
        [SerializeField] private NexusSettings _settings = NexusSettings.Initial;
        [SerializeField] private ObjectiveSourceId _source = new ObjectiveSourceId(2);
        [SerializeField] private ObjectiveId _access = new ObjectiveId(1);
        [SerializeField] private ObjectiveId _cooling = new ObjectiveId(2);
        [SerializeField] private ObjectiveId _stopped = new ObjectiveId(3);
        public NexusSettings Settings => _settings;
        public ObjectiveSourceId Source => _source;
        public ObjectiveId Access => _access;
        public ObjectiveId Cooling => _cooling;
        public ObjectiveId Stopped => _stopped;
        public bool IsValid => _settings.IsValid && _source.IsValid && _access.IsValid && _cooling.IsValid
            && _stopped.IsValid && _access != _cooling && _access != _stopped && _cooling != _stopped;
    }
}
