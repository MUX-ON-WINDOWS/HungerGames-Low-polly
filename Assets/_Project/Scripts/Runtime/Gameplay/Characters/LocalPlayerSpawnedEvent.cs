using Arena.Core.Events;

namespace Arena.Gameplay.Characters
{
    /// <summary>Raised when a locally controlled player character becomes active.</summary>
    public readonly struct LocalPlayerSpawnedEvent : IGameEvent
    {
        public readonly PlayerCharacterController Player;

        public LocalPlayerSpawnedEvent(PlayerCharacterController player)
        {
            Player = player;
        }
    }
}
