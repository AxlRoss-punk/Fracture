namespace Fracture.Contracts
{
    /// <summary>
    /// Contexto construido por la autoridad tras comprobar actividad, rayo y generación.
    /// La identidad (jugador, generación, tick) es exclusiva de interacción, no un CommandId.
    /// </summary>
    public readonly struct ValidatedInteraction
    {
        public PlayerId Player { get; }
        public ulong Generation { get; }
        public SimulationStep Step { get; }
        public bool Held { get; }
        public DevicePickupIntent DevicePickup { get; }
        public CampaignActionContext Context { get; }
        public float Distance { get; }

        public ValidatedInteraction(PlayerId player, ulong generation, SimulationStep step, bool held,
            DevicePickupIntent devicePickup = default, CampaignActionContext context = default, float distance = 0)
        {
            Player = player;
            Generation = generation;
            Step = step;
            Held = held;
            DevicePickup = devicePickup;
            Context = context;
            Distance = distance;
        }
    }
}
