using System;
using Arena.Gameplay.Match;

namespace Arena.Services.Matchmaking
{
    public enum MatchmakingState
    {
        Idle = 0,
        Searching = 1,
        MatchFound = 2,
        Cancelled = 3,
        Failed = 4,
    }

    /// <summary>
    /// Finds (or creates) a match. The local implementation starts an offline match immediately;
    /// an online implementation (lobby + matchmaker + relay) can replace it in the multiplayer phase.
    /// </summary>
    public interface IMatchmakingService
    {
        bool IsOnline { get; }

        MatchmakingState State { get; }

        /// <summary>Raised with the new state and a human-readable status message.</summary>
        event Action<MatchmakingState, string> StateChanged;

        event Action<MatchSettings> MatchFound;

        void StartSearch(GameMode mode, string playerName);

        void CancelSearch();
    }
}
