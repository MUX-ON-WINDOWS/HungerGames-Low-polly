using System;
using System.Collections.Generic;

namespace Arena.Services.Friends
{
    public enum FriendPresence
    {
        Unknown = 0,
        Offline = 1,
        Online = 2,
        InMatch = 3,
    }

    /// <summary>Read-only view of one friend.</summary>
    public readonly struct FriendInfo
    {
        public readonly string DisplayName;
        public readonly FriendPresence Presence;

        public FriendInfo(string displayName, FriendPresence presence)
        {
            DisplayName = displayName;
            Presence = presence;
        }
    }

    /// <summary>
    /// Friends list abstraction. The local implementation stores friends in the profile;
    /// an online implementation (e.g. Unity Gaming Services Friends) can replace it in the multiplayer phase.
    /// </summary>
    public interface IFriendsService
    {
        /// <summary>True when friends are real online accounts with live presence.</summary>
        bool IsOnline { get; }

        IReadOnlyList<FriendInfo> Friends { get; }

        event Action FriendsChanged;

        bool TryAddFriend(string displayName, out string error);

        void RemoveFriend(string displayName);
    }
}
