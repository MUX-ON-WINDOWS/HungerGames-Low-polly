using System;
using System.Collections.Generic;
using Arena.Gameplay.Characters.Appearance;

namespace Arena.Services.Profile
{
    /// <summary>Persistent data of the local player.</summary>
    [Serializable]
    public sealed class PlayerProfile
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public string DisplayName = "Survivor";
        public CharacterAppearance Appearance = new();
        public List<FriendRecord> Friends = new();
    }

    /// <summary>A friend as stored in the local profile.</summary>
    [Serializable]
    public sealed class FriendRecord
    {
        public string DisplayName;
        public string AddedUtc;
    }
}
