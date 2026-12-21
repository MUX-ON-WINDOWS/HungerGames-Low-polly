using System;
using System.Threading;
using Arena.Gameplay.Match;
using UnityEngine;

namespace Arena.Services.Matchmaking
{
    /// <summary>
    /// Offline matchmaking: briefly "searches", then creates a match with a fresh random seed.
    /// Other participants will be AI-controlled once the AI phase is implemented.
    /// </summary>
    public sealed class LocalMatchmakingService : IMatchmakingService
    {
        private CancellationTokenSource _cancellation;

        public bool IsOnline => false;

        public MatchmakingState State { get; private set; } = MatchmakingState.Idle;

        public event Action<MatchmakingState, string> StateChanged;
        public event Action<MatchSettings> MatchFound;

        public async void StartSearch(GameMode mode, string playerName)
        {
            if (State == MatchmakingState.Searching)
            {
                return;
            }

            _cancellation?.Dispose();
            _cancellation = new CancellationTokenSource();
            CancellationToken token = _cancellation.Token;

            try
            {
                SetState(MatchmakingState.Searching, $"Searching for a {mode.DisplayName()} match...");
                await Awaitable.WaitForSecondsAsync(1.2f, token);

                SetState(MatchmakingState.Searching, "Offline mode: preparing an arena for you...");
                await Awaitable.WaitForSecondsAsync(0.8f, token);

                MatchSettings settings = MatchSettings.CreateRandom(mode, playerName);
                SetState(MatchmakingState.MatchFound, $"Match found! {mode.DisplayName()} - arena seed {settings.Seed}");
                MatchFound?.Invoke(settings);
            }
            catch (OperationCanceledException)
            {
                SetState(MatchmakingState.Cancelled, "Search cancelled.");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                SetState(MatchmakingState.Failed, "Matchmaking failed. Please try again.");
            }
        }

        public void CancelSearch()
        {
            if (State == MatchmakingState.Searching)
            {
                _cancellation?.Cancel();
            }
        }

        private void SetState(MatchmakingState state, string message)
        {
            State = state;
            StateChanged?.Invoke(state, message);
        }
    }
}
