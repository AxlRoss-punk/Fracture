using System;
using System.Collections.Generic;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    /// <summary>Catálogo global: orden de bancos por parte coincide con CampaignSaveData.Part.Locations.</summary>
    [CreateAssetMenu(menuName = "Fracture/Gameplay/Part Recovery Data")]
    public sealed class PartRecoveryData : ScriptableObject
    {
        [Serializable] public sealed class Bank
        {
            public ulong Part, Location, RequiredGate;
            public int Segment = 1;
            public Vector3 Position;
        }
        [SerializeField] private Bank[] _banks = Array.Empty<Bank>();
        [SerializeField] private float _clearanceRadius = .4f;
        public float ClearanceRadius => _clearanceRadius;
        public Bank[] Banks => (Bank[])_banks.Clone();
        public PartRecoveryBank[] Capture()
        {
            if (!float.IsFinite(_clearanceRadius) || _clearanceRadius <= 0) throw new ArgumentException("Volumen de aparición inválido.");
            var ids = new HashSet<string>(); var counts = new Dictionary<string, int>();
            var result = new PartRecoveryBank[_banks.Length];
            for (int i = 0; i < _banks.Length; ++i)
            {
                var b = _banks[i];
                if (b == null || b.Part % 1000 < 1 || b.Part % 1000 > 3 || b.Part / 1000 < 1 || b.Part / 1000 > 3
                    || !ids.Add(b.Part + ":" + b.Location) || b.Segment <= 0 || !float.IsFinite(b.Position.sqrMagnitude))
                    throw new ArgumentException("Banco de recuperación inválido o repetido.");
                string key = b.Part + ":" + b.Segment;
                if (b.RequiredGate == 0) counts[key] = counts.TryGetValue(key, out var n) ? n + 1 : 1;
                else if (!counts.ContainsKey(key)) counts[key] = 0;
                result[i] = new PartRecoveryBank(b.Part, b.Location, b.Segment, b.RequiredGate);
            }
            // Dos alternativas incondicionales permiten elegir otra incluso con cualquier G cerrada.
            foreach (var count in counts) if (count.Value < 3) throw new ArgumentException("Cada parte/segmento requiere tres bancos seguros sin puertas.");
            for (ulong level = 1; level <= 3; ++level) for (ulong part = 1; part <= 3; ++part)
                if (Array.FindIndex(result, b => b.Part == level * 1000 + part) < 0) throw new ArgumentException("Falta una de las nueve partes.");
            return result;
        }
        public void RequireLocations(ulong part, ulong[] locations)
        {
            var expected = new List<ulong>(); foreach (var bank in Capture()) if (bank.Part == part) expected.Add(bank.Location);
            if (locations == null || locations.Length != expected.Count || locations.Length < 3 || locations[0] != 0)
                throw new ArgumentException("CampaignSaveData y bancos B6 no coinciden.");
            for (int i = 0; i < locations.Length; ++i) if (locations[i] != expected[i])
                throw new ArgumentException("Orden persistente de bancos B6 incompatible.");
        }
        public ulong CombineSignature(ulong hash)
        {
            var banks = Capture(); hash = GrenadeSignature.Add(hash, (ulong)banks.Length);
            hash = GrenadeSignature.Add(hash, BitConverter.ToUInt32(BitConverter.GetBytes(_clearanceRadius), 0));
            foreach (var b in _banks)
            {
                hash = GrenadeSignature.Add(hash, b.Part); hash = GrenadeSignature.Add(hash, b.Location);
                hash = GrenadeSignature.Add(hash, (ulong)b.Segment); hash = GrenadeSignature.Add(hash, b.RequiredGate);
                foreach (float v in new[] { b.Position.x, b.Position.y, b.Position.z })
                    hash = GrenadeSignature.Add(hash, BitConverter.ToUInt32(BitConverter.GetBytes(v), 0));
            }
            return hash;
        }
    }
}
