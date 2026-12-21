using Arena.Core.Events;

namespace Arena.Gameplay.Match
{
    /// <summary>Raised by <see cref="MatchBootstrap"/> once the arena is generated and the player has spawned.</summary>
    public readonly struct MatchStartedEvent : IGameEvent
    {
        public readonly MatchSettings Settings;

        public MatchStartedEvent(MatchSettings settings)
        {
            Settings = settings;
        }
    }
}
