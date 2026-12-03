using System;
using System.Globalization;
using System.Text;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Missions
{
    /// <summary>Catálogo común a menú, tres niveles y ambas composiciones. La firma no se incluye a sí misma.</summary>
    [CreateAssetMenu(menuName = "Fracture/Campaign/Manual Saves")]
    public sealed class CampaignSaveData : ScriptableObject
    {
        [Serializable] public sealed class Part
        {
            public ulong Id;
            public InstalledWeapons Weapon;
            public ulong[] Locations = new ulong[] { 0 }; // B3b: 0 = ubicación original, sin banco B6.
        }
        [SerializeField] private CampaignData _campaign;
        [SerializeField] private BossUnlockData _bosses;
        [SerializeField] private SaveStationData[] _stations = Array.Empty<SaveStationData>();
        [SerializeField] private Part[] _parts = Array.Empty<Part>();
        [SerializeField] private int _initialLives = 3;
        [SerializeField] private float _capacity = 100, _initialEnergy = 100;
        public CampaignData Campaign => _campaign;
        public SaveStationData[] Stations => (SaveStationData[])_stations.Clone();
        public CampaignSaveContent CreateContent(CampaignFeatureProfile profile)
        {
            if (profile == null || !profile.Uses(CampaignSystems.ManualSaves) || !_campaign || !_campaign.IsValid || !_bosses)
                throw new ArgumentException("ManualSaves necesita catálogo, jefes y perfil D058.");
            if (_stations.Length != 6) throw new ArgumentException("Se requieren las seis estaciones de campaña.");
            var content = new CampaignSaveContent(_campaign.CampaignId, profile.ContentVersion, profile.Signature,
                _initialLives, _capacity, _initialEnergy, Array.ConvertAll(_stations, s => s.Capture()),
                Array.ConvertAll(_parts, p => new CampaignSavedPartDefinition(p.Id, p.Weapon, p.Locations)),
                Array.ConvertAll(_bosses.Capture(), b => new CampaignSavedBossDefinition(b.Bit, b.Level, b.Grants)));
            foreach (var level in new[] { LevelId.N1, LevelId.N2, LevelId.N3 })
                if (content.FindStart(level) == null || Array.FindAll(content.Profiles, p => p.Level == level).Length != 2)
                    throw new ArgumentException("Cada nivel necesita S0 y S1, con S0 de inicio.");
            foreach (var station in content.Profiles)
                if (!station.AllowsCompletion) throw new ArgumentException("Cada estación debe admitir el indicador final sin cambiar su progreso seguro.");
            return content;
        }
        /// <summary>Componer una vez sobre S_B3; incluye listas, orden de alternativas y políticas de cada estación.</summary>
        public ulong CombineSignature(ulong previous)
        {
            var b = new StringBuilder(previous.ToString(CultureInfo.InvariantCulture));
            void Add(object v) { b.Append('|').Append(Convert.ToString(v, CultureInfo.InvariantCulture)); }
            Add("ManualSaves.B4b.1"); Add(_campaign ? _campaign.CampaignId : ""); Add(_initialLives); Add(_capacity); Add(_initialEnergy);
            Add(_stations.Length);
            foreach (var s in _stations)
            {
                var p = s.Capture(); Add(s.HoldSeconds); Add(s.Range); Add(p.Id); Add(p.StationId); Add(p.StationName);
                Add(p.Level); Add(p.IsLevelStart); Add(p.AllowsCompletion);
                foreach (var id in p.PlayerPoseIds) Add(id);
                var positions = s.RestoreProfile.PlayerPositions; var yaw = s.RestoreProfile.PlayerYaw;
                for (int i = 0; i < 3; ++i) { Add(positions[i].x); Add(positions[i].y); Add(positions[i].z); Add(yaw[i]); }
                foreach (var m in s.RestoreProfile.MechanismPoses)
                { Add(m.Pose); Add(m.Position.x); Add(m.Position.y); Add(m.Position.z); Add(m.Euler.x); Add(m.Euler.y); Add(m.Euler.z); }
                foreach (var ids in new[] { p.EnemyIds, p.BreakableIds, p.CapsuleIds, p.RewardIds })
                { Add(ids.Length); foreach (var id in ids) Add(id); }
                Add(p.Objectives.Length); foreach (var o in p.Objectives)
                {
                    Add(o.Id); Add(o.Requires.Length); foreach (var id in o.Requires) Add(id);
                    Add(o.Excludes.Length); foreach (var id in o.Excludes) Add(id);
                    Add(o.Mechanisms.Length); foreach (var m in o.Mechanisms)
                    { Add(m.Id); Add(m.StateId); Add(m.ItemId); Add(m.Polarity); Add(m.PoseId); }
                    Add(o.AlternativeMechanisms.Length); foreach (var m in o.AlternativeMechanisms)
                    { Add(m.Id); Add(m.StateId); Add(m.ItemId); Add(m.Polarity); Add(m.PoseId); }
                }
                // No altera la firma de perfiles anteriores sin mecanismos independientes.
                if (p.Mechanisms.Length != 0)
                {
                    Add("IndependentMechanisms.B4c.1"); Add(p.Mechanisms.Length);
                    foreach (var m in p.Mechanisms)
                    { Add(m.Id); Add(m.StateId); Add(m.ItemId); Add(m.Polarity); Add(m.PoseId); }
                    Add(p.AlternativeMechanisms.Length);
                    foreach (var m in p.AlternativeMechanisms)
                    { Add(m.Id); Add(m.StateId); Add(m.ItemId); Add(m.Polarity); Add(m.PoseId); }
                }
            }
            Add(_parts.Length); foreach (var p in _parts) { Add(p.Id); Add(p.Weapon); Add(p.Locations.Length); foreach (var id in p.Locations) Add(id); }
            foreach (var boss in _bosses.Capture()) { Add(boss.Bit); Add(boss.Actor.Value); Add(boss.Level); Add(boss.Grants); }
            ulong hash = 14695981039346656037UL;
            foreach (byte c in Encoding.UTF8.GetBytes(b.ToString())) hash = unchecked((hash ^ c) * 1099511628211UL);
            return hash == 0 ? 1 : hash;
        }
    }
}
