using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "FRACTURE/D058/Catálogo de recargas")]
    public sealed class EnergyWorldData : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public ulong Id;
            public EnergyObjectKind Kind;
            [Tooltip("Solo cápsulas liberadas por un frágil; cero para cápsulas sueltas.")]
            public ulong ReleasedBy;
        }
        [SerializeField] private LevelId _level;
        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();
        public LevelId Level => _level;
        public EnergyObjectDefinition[] Capture()
        {
            if (_level != LevelId.N1 && _level != LevelId.N2 && _level != LevelId.N3) throw new ArgumentException("Catálogo energético sin nivel N1–N3.");
            var rows = new EnergyObjectDefinition[_entries.Length];
            for (int i = 0; i < rows.Length; ++i)
            {
                var row = _entries[i] ?? throw new ArgumentException("Entrada energética vacía.");
                rows[i] = new EnergyObjectDefinition(new EntityId(row.Id), row.Kind, new EntityId(row.ReleasedBy));
            }
            EnergyPickupRules.ValidateCatalog(rows); return rows;
        }
        public string Signature
        {
            get
            {
                var rows = Capture(); Array.Sort(rows, (a, b) => a.Id.Value.CompareTo(b.Id.Value));
                return _level + ":" + string.Join(";", Array.ConvertAll(rows, r => r.Id.Value + "/" + (byte)r.Kind + "/" + r.ReleasedBy.Value));
            }
        }
    }
}
