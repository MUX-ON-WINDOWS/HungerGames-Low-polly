using System;
using System.Collections.Generic;
using System.Globalization;
using Arena.Services.Profile;

namespace Arena.Services.Friends
{
    /// <summary>
    /// Offline friends list stored in the local profile. Presence is always <see cref="FriendPresence.Unknown"/>
    /// because there is no online service yet.
    /// </summary>
    public sealed class LocalFriendsService : IFriendsService
    {
        public const int MaxFriends = 100;

        private readonly PlayerProfileService _profiles;
        private readonly List<FriendInfo> _friends = new();

        public LocalFriendsService(PlayerProfileService profiles)
        {
            _profiles = profiles;
            Rebuild();
        }

        public bool IsOnline => false;

        public IReadOnlyList<FriendInfo> Friends => _friends;

        public event Action FriendsChanged;

        public bool TryAddFriend(string displayName, out string error)
        {
            if (!PlayerProfileService.ValidateName(displayName, out error))
            {
                return false;
            }

            string name = displayName.Trim();
            if (string.Equals(name, _profiles.DisplayName, StringComparison.OrdinalIgnoreCase))
            {
                error = "You cannot add yourself.";
                return false;
            }

            List<FriendRecord> records = _profiles.Profile.Friends;
            if (records.Exists(f => string.Equals(f.DisplayName, name, StringComparison.OrdinalIgnoreCase)))
            {
                error = $"{name} is already your friend.";
                return false;
            }

            if (records.Count >= MaxFriends)
            {
                error = $"You can have at most {MaxFriends} friends.";
                return false;
            }

            records.Add(new FriendRecord { DisplayName = name, AddedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) });
            _profiles.Save();
            Rebuild();
            FriendsChanged?.Invoke();
            return true;
        }

        public void RemoveFriend(string displayName)
        {
            int removed = _profiles.Profile.Friends.RemoveAll(f => string.Equals(f.DisplayName, displayName, StringComparison.OrdinalIgnoreCase));
            if (removed == 0)
            {
                return;
            }

            _profiles.Save();
            Rebuild();
            FriendsChanged?.Invoke();
        }

        private void Rebuild()
        {
            _friends.Clear();
            foreach (FriendRecord record in _profiles.Profile.Friends)
            {
                _friends.Add(new FriendInfo(record.DisplayName, FriendPresence.Unknown));
            }

            _friends.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
