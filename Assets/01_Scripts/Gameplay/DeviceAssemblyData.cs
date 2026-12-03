using System;
using Fracture.Contracts;
using UnityEngine;

namespace Fracture.Gameplay
{
    [CreateAssetMenu(menuName = "Fracture/Device Assembly Data")]
    public sealed class DeviceAssemblyData : ScriptableObject
    {
        [Serializable]
        public sealed class LevelEntry
        {
            public LevelId Level;
            public LevelId Previous;
        }
        [Serializable]
        public sealed class PieceEntry
        {
            [Tooltip("ID estable positivo (1..long.MaxValue). No reutilizar IDs al reordenar/eliminar contenido.")]
            public long Id;
            public string DisplayName;
            public LevelId Level;
            public bool RequiredForAssembly = true;
            [Tooltip("Concede sus habilidades al aceptar la pieza, aunque falten otras requeridas para ensamblar.")]
            public bool GrantOnPickup;
            [Tooltip("Se concede automáticamente al llegar a un nivel descendiente, sin guardado dentro del nivel.")]
            public bool InheritOnLaterLevels = true;
            [Tooltip("IDs numéricos abiertos: Empuje=1, Gravedad=2, Magnetismo=3, Viento=4. Un adaptador nuevo puede definir otro ID.")]
            public int[] AbilityIds = Array.Empty<int>();
            [Tooltip("IDs de extensiones consumidas por adaptadores futuros (módulo/efecto).")]
            public string[] Modules = Array.Empty<string>();
            public string PickupMessage;
            public string GrantMessage;
            public string NextStepText;
            public string LockedText;
        }
        [SerializeField, Tooltip("Desactivar devuelve todos los permisos desde el inicio. Se lee al iniciar la sesión.")]
        private bool _blockingEnabled = true;
        [SerializeField, Tooltip("Opcional: null = silencio. Solo recogidas vivas, sin reproducir historia.")]
        private AudioClip _pieceCollectedClip;
        [SerializeField] private AudioClip _assembledClip;
        [SerializeField] private AudioClip _abilityInstalledClip;
        [SerializeField] private LevelEntry[] _levels =
        {
            new LevelEntry { Level = LevelId.N1 },
            new LevelEntry { Level = LevelId.N2, Previous = LevelId.N1 },
            new LevelEntry { Level = LevelId.N3, Previous = LevelId.N2 }
        };
        [SerializeField] private PieceEntry[] _pieces =
        {
            new PieceEntry { Id = 1001, DisplayName = "Componente A", Level = LevelId.N1, GrantOnPickup = true,
                AbilityIds = new[] { (int)AbilityKind.Push }, PickupMessage = "Componente A recogido",
                GrantMessage = "Componente A instalado: Empuje (1)", NextStepText = "Recoge el componente A del dispositivo (E)" },
            new PieceEntry { Id = 1002, DisplayName = "Componente B", Level = LevelId.N1,
                AbilityIds = new[] { (int)AbilityKind.Gravity }, PickupMessage = "Componente B recogido",
                GrantMessage = "Dispositivo ensamblado: Empuje y Gravedad", NextStepText = "Recoge el componente B del dispositivo (E)" },
            new PieceEntry { Id = 2001, DisplayName = "Núcleo magnético", Level = LevelId.N2,
                AbilityIds = new[] { (int)AbilityKind.Magnetism }, GrantMessage = "Núcleo magnético: Magnetismo (3)",
                NextStepText = "Recoge el núcleo magnético (E)" },
            new PieceEntry { Id = 3001, DisplayName = "Núcleo de viento", Level = LevelId.N3,
                AbilityIds = new[] { (int)AbilityKind.Wind }, GrantMessage = "Núcleo de viento: Viento (5)",
                NextStepText = "Recoge el núcleo de viento (E)" }
        };
        public bool BlockingEnabled => _blockingEnabled;
        // Los clips son presentación local: no forman parte de la firma ni del estado replicado.
        public AudioClip GetFeedbackClip(DeviceFeedbackKind kind)
        {
            switch (kind)
            {
                case DeviceFeedbackKind.PieceCollected: return _pieceCollectedClip;
                case DeviceFeedbackKind.Assembled: return _assembledClip;
                case DeviceFeedbackKind.AbilityInstalled: return _abilityInstalledClip;
                default: return null;
            }
        }
        public DeviceAssemblyCatalog CreateCatalog()
        {
            if (_levels == null || _pieces == null) throw new ArgumentException("Faltan tablas del dispositivo.");
            var levels = new DeviceLevelDefinition[_levels.Length];
            for (int i = 0; i < levels.Length; ++i)
            {
                if (_levels[i] == null) throw new ArgumentException("Fila de nivel vacía.");
                levels[i] = new DeviceLevelDefinition(_levels[i].Level, _levels[i].Previous);
            }
            var pieces = new DevicePieceDefinition[_pieces.Length];
            for (int i = 0; i < pieces.Length; ++i)
            {
                var p = _pieces[i];
                if (p == null || p.Id <= 0) throw new ArgumentException("Fila de pieza vacía o ID inválido.");
                var abilities = p.AbilityIds == null ? Array.Empty<AbilityKind>() : new AbilityKind[p.AbilityIds.Length];
                for (int j = 0; j < abilities.Length; ++j) abilities[j] = (AbilityKind)p.AbilityIds[j];
                pieces[i] = new DevicePieceDefinition((ulong)p.Id, p.DisplayName, p.Level, p.RequiredForAssembly,
                    abilities, p.Modules, p.InheritOnLaterLevels, p.PickupMessage, p.GrantMessage, p.NextStepText, p.LockedText,
                    p.GrantOnPickup);
            }
            return new DeviceAssemblyCatalog(levels, pieces);
        }
    }
}
