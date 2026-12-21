using UnityEngine;

namespace Arena.Gameplay.Match
{
    /// <summary>
    /// Carries the settings of the match being started from the menu into the arena scene.
    /// When the arena scene is started directly in the editor, a random Free For All session is created.
    /// </summary>
    public static class MatchSession
    {
        public static MatchSettings Current { get; private set; }

        public static void Begin(MatchSettings settings)
        {
            Current = settings;
        }

        public static MatchSettings GetOrCreate()
        {
            Current ??= MatchSettings.CreateRandom(GameMode.FreeForAll, "Player");
            return Current;
        }

        public static void End()
        {
            Current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }
    }
}
