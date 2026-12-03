using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "FRACTURE/D058/Energía")]
    public sealed class EnergyData : ScriptableObject
    {
        [SerializeField] private float _capacity = 100, _initial = 100;
        [SerializeField] private float _push = 10, _gravity = 20, _magnetism = 15, _wind = 25;
        [SerializeField] private float _capsule = 25, _neutralization = 20;
        [SerializeField] private float _delay = 3, _rate = 5, _ceiling = 40, _breakImpulse = 20;
        public EnergySettings Capture() => new EnergySettings(_capacity, _initial, _push, _gravity, _magnetism, _wind,
            _capsule, _neutralization, _delay, _rate, _ceiling, _breakImpulse);
        public string Signature
        {
            get
            {
                Capture();
                return string.Join("/", Array.ConvertAll(new[] { _capacity, _initial, _push, _gravity, _magnetism,
                    _wind, _capsule, _neutralization, _delay, _rate, _ceiling, _breakImpulse },
                    v => v.ToString("R", System.Globalization.CultureInfo.InvariantCulture)));
            }
        }
        /// <summary>Firma compartida de autoría: incluir B1 y los demás sistemas en otherSharedRules. No firmar solo B2.</summary>
        public ulong CombineSignature(ulong otherSharedRules, params EnergyWorldData[] catalogs)
        {
            if (otherSharedRules == 0 || catalogs == null || catalogs.Length != 3) throw new ArgumentException("Se requieren la firma anterior y los tres catálogos N1–N3.");
            var sorted = (EnergyWorldData[])catalogs.Clone();
            foreach (var catalog in sorted) if (!catalog) throw new ArgumentException("Catálogo ausente.");
            Array.Sort(sorted, (a, b) => a.Level.CompareTo(b.Level));
            ulong hash = 14695981039346656037UL;
            void Add(string value)
            {
                hash = unchecked((hash ^ (ulong)value.Length) * 1099511628211UL);
                foreach (char c in value) hash = unchecked((hash ^ c) * 1099511628211UL);
            }
            Add("fracture/d058/energy/1"); Add(otherSharedRules.ToString(System.Globalization.CultureInfo.InvariantCulture)); Add(Signature);
            for (int i = 0; i < sorted.Length; ++i)
            {
                if ((i > 0 && sorted[i - 1].Level == sorted[i].Level)) throw new ArgumentException("Nivel energético repetido.");
                Add(sorted[i].Signature);
            }
            return hash == 0 ? 1 : hash;
        }
    }
}
