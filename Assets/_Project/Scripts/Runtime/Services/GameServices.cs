using Arena.Core.Services;
using Arena.Gameplay.Characters.Appearance;
using Arena.Services.Friends;
using Arena.Services.Matchmaking;
using Arena.Services.Profile;
using UnityEngine;

namespace Arena.Services
{
    /// <summary>
    /// Creates and registers the game-wide services before the first scene loads,
    /// so every scene (menu, arena, test scenes) can rely on them.
    /// Swap the local implementations for online ones here in the multiplayer phase.
    /// </summary>
    public static class GameServices
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            var profiles = new PlayerProfileService();
            ServiceLocator.Register(profiles);
            ServiceLocator.Register<IPlayerAppearanceSource>(profiles);
            ServiceLocator.Register<IFriendsService>(new LocalFriendsService(profiles));
            ServiceLocator.Register<IMatchmakingService>(new LocalMatchmakingService());
        }
    }
}
