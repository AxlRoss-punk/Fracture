using System;
using Fracture.Contracts;
using UnityEngine;
using EntityId = Fracture.Contracts.EntityId;

namespace Fracture.Missions
{
    [CreateAssetMenu(menuName = "Fracture/Campaign/Boss Unlock Data")]
    public sealed class BossUnlockData : ScriptableObject
    {
        [Serializable] public sealed class Row { public LevelId Level; public ulong Actor; public byte Bit; public AbilityPermissionMask Grants; }
        [SerializeField] private Row[] _bosses = Array.Empty<Row>();
        public BossUnlockEntry[] Capture()
        {
            if (_bosses == null) throw new ArgumentException("Falta el catálogo de jefes.");
            var entries = new BossUnlockEntry[_bosses.Length];
            for (int i = 0; i < entries.Length; ++i)
            {
                var row = _bosses[i] ?? throw new ArgumentException("Fila de jefe vacía.");
                entries[i] = new BossUnlockEntry(row.Level, new EntityId(row.Actor), row.Bit, row.Grants);
            }
            // Validar también al montar, antes de abrir la simulación.
            new BossUnlockRules(entries, 1, 1);
            return entries;
        }
    }
}
