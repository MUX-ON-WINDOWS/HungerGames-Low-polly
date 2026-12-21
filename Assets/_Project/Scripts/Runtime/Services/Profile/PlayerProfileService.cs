using System;
using System.IO;
using System.Text.RegularExpressions;
using Arena.Gameplay.Characters.Appearance;
using UnityEngine;

namespace Arena.Services.Profile
{
    /// <summary>
    /// Loads, edits and saves the local player profile (name, appearance, friends) as JSON in
    /// <see cref="Application.persistentDataPath"/>. Also acts as the appearance source for gameplay.
    /// </summary>
    public sealed class PlayerProfileService : IPlayerAppearanceSource
    {
        public const int MinNameLength = 3;
        public const int MaxNameLength = 16;

        private const string FileName = "profile.json";
        private static readonly Regex ValidName = new("^[A-Za-z0-9 _-]+$");

        private readonly string _filePath;

        public PlayerProfileService()
        {
            _filePath = Path.Combine(Application.persistentDataPath, FileName);
            Profile = Load();
        }

        public PlayerProfile Profile { get; }

        public string DisplayName => Profile.DisplayName;

        public CharacterAppearance LocalAppearance => Profile.Appearance;

        public event Action<CharacterAppearance> LocalAppearanceChanged;
        public event Action<string> DisplayNameChanged;

        public void SetAppearance(CharacterAppearance appearance)
        {
            if (appearance == null)
            {
                return;
            }

            Profile.Appearance = appearance.Clone();
            Save();
            LocalAppearanceChanged?.Invoke(Profile.Appearance);
        }

        public bool TrySetDisplayName(string name, out string error)
        {
            if (!ValidateName(name, out error))
            {
                return false;
            }

            Profile.DisplayName = name.Trim();
            Save();
            DisplayNameChanged?.Invoke(Profile.DisplayName);
            return true;
        }

        /// <summary>Validates a player or friend name: 3–16 characters, letters, digits, space, _ or -.</summary>
        public static bool ValidateName(string name, out string error)
        {
            string trimmed = name?.Trim() ?? string.Empty;
            if (trimmed.Length < MinNameLength || trimmed.Length > MaxNameLength)
            {
                error = $"Name must be {MinNameLength}-{MaxNameLength} characters.";
                return false;
            }

            if (!ValidName.IsMatch(trimmed))
            {
                error = "Only letters, digits, spaces, _ and - are allowed.";
                return false;
            }

            error = null;
            return true;
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(_filePath, JsonUtility.ToJson(Profile, prettyPrint: true));
            }
            catch (Exception exception)
            {
                Debug.LogError($"[Profile] Could not save profile to {_filePath}: {exception.Message}");
            }
        }

        private PlayerProfile Load()
        {
            try
            {
                if (File.Exists(_filePath))
                {
                    PlayerProfile loaded = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(_filePath));
                    if (loaded != null)
                    {
                        loaded.Appearance ??= new CharacterAppearance();
                        loaded.Friends ??= new System.Collections.Generic.List<FriendRecord>();
                        return loaded;
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[Profile] Could not read profile ({exception.Message}); creating a new one.");
            }

            var profile = new PlayerProfile
            {
                DisplayName = "Survivor" + UnityEngine.Random.Range(100, 1000),
            };
            Debug.Log($"[Profile] Created new profile at {_filePath}.");
            return profile;
        }
    }
}
