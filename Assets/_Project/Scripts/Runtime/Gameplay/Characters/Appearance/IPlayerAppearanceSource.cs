using System;

namespace Arena.Gameplay.Characters.Appearance
{
    /// <summary>
    /// Provides the local player's chosen appearance. Implemented by the profile service
    /// (Arena.Services) and registered in the ServiceLocator, so gameplay code does not
    /// depend on how or where profiles are stored.
    /// </summary>
    public interface IPlayerAppearanceSource
    {
        CharacterAppearance LocalAppearance { get; }

        event Action<CharacterAppearance> LocalAppearanceChanged;
    }
}
