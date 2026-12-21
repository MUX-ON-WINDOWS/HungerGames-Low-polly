using System;

namespace Arena.Gameplay.Match
{
    /// <summary>Everything needed to start a match. Produced by matchmaking, consumed by the arena scene.</summary>
    [Serializable]
    public sealed class MatchSettings
    {
        public GameMode Mode = GameMode.FreeForAll;

        /// <summary>World generation seed. Every match gets a new seed, so every arena layout is different.</summary>
        public int Seed;

        public int MaxParticipants = 24;

        public string LocalPlayerName = "Player";

        public static MatchSettings CreateRandom(GameMode mode, string localPlayerName)
        {
            return new MatchSettings
            {
                Mode = mode,
                Seed = new Random().Next(1, int.MaxValue),
                LocalPlayerName = localPlayerName,
            };
        }
    }
}
