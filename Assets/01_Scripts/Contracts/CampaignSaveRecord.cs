using System;

namespace Fracture.Contracts
{
    /// <summary>DTO para B4/B5. Identidades estables, sin referencias Unity ni E/S. El serializador se añade en B5.</summary>
    public sealed class CampaignSaveRecord
    {
        public const int CurrentVersion = 1;
        public int Version { get; }
        public string SaveId { get; }
        public string CampaignId { get; }
        public string ContentVersion { get; }
        public ulong ProfileSignature { get; }
        public ulong RunId { get; }
        public LevelId Level { get; }
        public ulong StationId { get; }
        public AbilityPermissionSnapshot Permissions { get; }
        public WeaponInventorySnapshot Inventory { get; }
        private readonly PlayerResourceSnapshot[] _players;
        public PlayerResourceSnapshot[] Players => (PlayerResourceSnapshot[])_players.Clone();
        public CampaignSaveRecord(string saveId, string campaignId, string contentVersion, ulong signature,
            ulong runId, LevelId level, ulong stationId, AbilityPermissionSnapshot permissions,
            WeaponInventorySnapshot inventory, PlayerResourceSnapshot[] players, int version = CurrentVersion)
        {
            if (version != CurrentVersion || string.IsNullOrWhiteSpace(saveId) || string.IsNullOrWhiteSpace(campaignId)
                || string.IsNullOrWhiteSpace(contentVersion) || signature == 0 || runId == 0
                || level == LevelId.None || !Enum.IsDefined(typeof(LevelId), level) || stationId == 0 || inventory == null || players == null
                || players.Length == 0 || players.Length > 2)
                throw new ArgumentException("Guardado incompleto o de una versión incompatible.");
            _players = (PlayerResourceSnapshot[])players.Clone();
            for (int i = 0; i < _players.Length; ++i)
                if (!_players[i].Player.IsValid || _players[i].Generation == 0
                    || (i > 0 && _players[0].Player == _players[i].Player))
                    throw new ArgumentException("Jugador de guardado ausente o repetido.");
            Array.Sort(_players, (a, b) => a.Player.Value.CompareTo(b.Player.Value));
            Version = version; SaveId = saveId; CampaignId = campaignId; ContentVersion = contentVersion;
            ProfileSignature = signature; RunId = runId; Level = level; StationId = stationId;
            Permissions = permissions; Inventory = inventory;
        }
        // Las vidas NO se guardan en la foto de estación: restaurarla usa el contador vivo de CampaignRunSnapshot.
    }
}
