namespace Arena.Gameplay.Match
{
    /// <summary>Available game modes. Only Free For All exists for now.</summary>
    public enum GameMode
    {
        FreeForAll = 0,
    }

    public static class GameModeExtensions
    {
        public static string DisplayName(this GameMode mode)
        {
            switch (mode)
            {
                case GameMode.FreeForAll:
                    return "Free For All";
                default:
                    return mode.ToString();
            }
        }
    }
}
