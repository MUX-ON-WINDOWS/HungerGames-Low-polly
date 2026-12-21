using System;
using Arena.Core.Services;
using Arena.Gameplay.Characters.Appearance;
using Arena.Gameplay.Match;
using Arena.Services.Friends;
using Arena.Services.Matchmaking;
using Arena.Services.Profile;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Arena.UI.MainMenu
{
    /// <summary>
    /// Main menu: character customization (with a live 3D preview), friends list and matchmaking.
    /// All data goes through services, so online implementations can replace the local ones later.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private const string SelectedClass = "selected";
        private const string HiddenClass = "hidden";

        [SerializeField] private UIDocument _document;
        [SerializeField] private CharacterAppearanceApplier _preview;

        [Tooltip("Transform rotated when dragging over the preview area.")]
        [SerializeField] private Transform _previewTurntable;
        [SerializeField, Min(0f)] private float _dragDegreesPerPixel = 0.4f;

        private PlayerProfileService _profiles;
        private IFriendsService _friends;
        private IMatchmakingService _matchmaking;
        private CharacterAppearance _appearance;
        private GameMode _selectedMode = GameMode.FreeForAll;

        private Label _playerNameLabel;
        private TextField _nameField;
        private Label _nameError;
        private VisualElement _optionsContainer;
        private TextField _friendNameField;
        private Label _friendError;
        private ScrollView _friendsScroll;
        private Label _friendsNote;
        private VisualElement _overlay;
        private Label _overlayTitle;
        private Label _overlayStatus;
        private Button _cancelSearchButton;
        private Button _findMatchButton;
        private VisualElement _previewArea;
        private bool _dragging;
        private bool _loadingMatch;

        private void Start()
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;

            if (!ServiceLocator.TryGet(out _profiles) || !ServiceLocator.TryGet(out _friends) || !ServiceLocator.TryGet(out _matchmaking))
            {
                Debug.LogError("[MainMenu] Game services are not registered.");
                enabled = false;
                return;
            }

            _appearance = _profiles.LocalAppearance.Clone();
            if (_preview != null && _preview.Catalog != null)
            {
                _appearance.Clamp(_preview.Catalog);
            }

            BindElements(_document.rootVisualElement);
            BuildCustomizationOptions();
            RefreshName();
            RefreshFriends();
            ApplyPreview();

            _friends.FriendsChanged += RefreshFriends;
            _matchmaking.StateChanged += OnMatchmakingStateChanged;
            _matchmaking.MatchFound += OnMatchFound;
        }

        private void OnDestroy()
        {
            if (_friends != null)
            {
                _friends.FriendsChanged -= RefreshFriends;
            }

            if (_matchmaking != null)
            {
                _matchmaking.StateChanged -= OnMatchmakingStateChanged;
                _matchmaking.MatchFound -= OnMatchFound;
                _matchmaking.CancelSearch();
            }
        }

        private void BindElements(VisualElement root)
        {
            _playerNameLabel = root.Q<Label>("player-name-label");
            _nameField = root.Q<TextField>("name-field");
            _nameError = root.Q<Label>("name-error");
            _optionsContainer = root.Q<VisualElement>("options-container");
            _friendNameField = root.Q<TextField>("friend-name-field");
            _friendError = root.Q<Label>("friend-error");
            _friendsScroll = root.Q<ScrollView>("friends-scroll");
            _friendsNote = root.Q<Label>("friends-note");
            _overlay = root.Q<VisualElement>("matchmaking-overlay");
            _overlayTitle = root.Q<Label>("overlay-title");
            _overlayStatus = root.Q<Label>("overlay-status");
            _cancelSearchButton = root.Q<Button>("cancel-search-button");
            _findMatchButton = root.Q<Button>("find-match-button");
            _previewArea = root.Q<VisualElement>("preview-area");

            _nameField.maxLength = PlayerProfileService.MaxNameLength;
            _friendNameField.maxLength = PlayerProfileService.MaxNameLength;
            _friendNameField.textEdition.placeholder = "Friend's player name";

            root.Q<Button>("name-save-button").clicked += SaveName;
            root.Q<Button>("randomize-button").clicked += RandomizeAppearance;
            root.Q<Button>("add-friend-button").clicked += AddFriend;
            root.Q<Button>("quit-button").clicked += Quit;
            root.Q<Button>("mode-ffa").clicked += () => SelectMode(GameMode.FreeForAll);
            _findMatchButton.clicked += FindMatch;
            _cancelSearchButton.clicked += () => _matchmaking.CancelSearch();

            _nameField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    SaveName();
                }
            });

            _friendNameField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
                {
                    AddFriend();
                }
            });

            _previewArea.RegisterCallback<PointerDownEvent>(OnPreviewPointerDown);
            _previewArea.RegisterCallback<PointerMoveEvent>(OnPreviewPointerMove);
            _previewArea.RegisterCallback<PointerUpEvent>(OnPreviewPointerUp);

            _overlay.AddToClassList(HiddenClass);
            _friendsNote.text = _friends.IsOnline
                ? string.Empty
                : "Offline mode: friends are saved on this PC. Online presence and invites arrive with multiplayer.";
        }

        // ---------------------------------------------------------------- Customization

        private void BuildCustomizationOptions()
        {
            _optionsContainer.Clear();
            CharacterCustomizationCatalog catalog = _preview != null ? _preview.Catalog : null;
            if (catalog == null)
            {
                _optionsContainer.Add(new Label("Customization catalog missing.") { name = "catalog-error" });
                return;
            }

            AddColorOption("Skin tone", catalog.SkinTones, () => _appearance.SkinTone, v => _appearance.SkinTone = v);
            AddColorOption("Outfit", catalog.OutfitColors, () => _appearance.OutfitColor, v => _appearance.OutfitColor = v);
            AddColorOption("Pants", catalog.PantsColors, () => _appearance.PantsColor, v => _appearance.PantsColor = v);
            AddChoiceOption("Headwear", catalog.HeadwearNames, () => _appearance.Headwear, v => _appearance.Headwear = v);
            AddColorOption("Hair / headwear color", catalog.HeadwearColors, () => _appearance.HeadwearColor, v => _appearance.HeadwearColor = v);
            AddChoiceOption("Backpack", catalog.BackpackNames, () => _appearance.Backpack, v => _appearance.Backpack = v);
        }

        private void AddColorOption(string title, Color[] colors, Func<int> getter, Action<int> setter)
        {
            VisualElement row = AddOptionGroup(title);
            for (int i = 0; i < colors.Length; i++)
            {
                int index = i;
                var swatch = new VisualElement();
                swatch.AddToClassList("swatch");
                swatch.style.backgroundColor = colors[i];
                swatch.RegisterCallback<ClickEvent>(_ => SelectOption(row, swatch, setter, index));
                if (getter() == index)
                {
                    swatch.AddToClassList(SelectedClass);
                }

                row.Add(swatch);
            }
        }

        private void AddChoiceOption(string title, string[] names, Func<int> getter, Action<int> setter)
        {
            VisualElement row = AddOptionGroup(title);
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var chip = new Button { text = names[i] };
                chip.AddToClassList("chip");
                chip.clicked += () => SelectOption(row, chip, setter, index);
                if (getter() == index)
                {
                    chip.AddToClassList(SelectedClass);
                }

                row.Add(chip);
            }
        }

        private VisualElement AddOptionGroup(string title)
        {
            var label = new Label(title);
            label.AddToClassList("field-label");
            _optionsContainer.Add(label);

            var row = new VisualElement();
            row.AddToClassList("option-row");
            _optionsContainer.Add(row);
            return row;
        }

        private void SelectOption(VisualElement row, VisualElement selected, Action<int> setter, int index)
        {
            foreach (VisualElement child in row.Children())
            {
                child.EnableInClassList(SelectedClass, child == selected);
            }

            setter(index);
            ApplyPreview();
            _profiles.SetAppearance(_appearance);
        }

        private void RandomizeAppearance()
        {
            if (_preview == null || _preview.Catalog == null)
            {
                return;
            }

            _appearance = CharacterAppearance.CreateRandom(_preview.Catalog, new System.Random());
            BuildCustomizationOptions();
            ApplyPreview();
            _profiles.SetAppearance(_appearance);
        }

        private void ApplyPreview()
        {
            if (_preview != null)
            {
                _preview.Apply(_appearance);
            }
        }

        private void SaveName()
        {
            if (_profiles.TrySetDisplayName(_nameField.value, out string error))
            {
                _nameError.text = string.Empty;
                RefreshName();
            }
            else
            {
                _nameError.text = error;
            }
        }

        private void RefreshName()
        {
            _nameField.SetValueWithoutNotify(_profiles.DisplayName);
            _playerNameLabel.text = _profiles.DisplayName;
        }

        // ---------------------------------------------------------------- Friends

        private void AddFriend()
        {
            if (_friends.TryAddFriend(_friendNameField.value, out string error))
            {
                _friendNameField.SetValueWithoutNotify(string.Empty);
                _friendError.text = string.Empty;
            }
            else
            {
                _friendError.text = error;
            }
        }

        private void RefreshFriends()
        {
            _friendsScroll.Clear();

            if (_friends.Friends.Count == 0)
            {
                var empty = new Label("No friends yet. Add someone by their player name.");
                empty.AddToClassList("note");
                _friendsScroll.Add(empty);
                return;
            }

            foreach (FriendInfo friend in _friends.Friends)
            {
                var row = new VisualElement();
                row.AddToClassList("friend-row");

                var dot = new VisualElement();
                dot.AddToClassList("presence-dot");
                dot.AddToClassList("presence-" + friend.Presence.ToString().ToLowerInvariant());
                row.Add(dot);

                var info = new VisualElement();
                info.AddToClassList("friend-info");
                info.Add(new Label(friend.DisplayName) { name = "friend-name" });
                var presence = new Label(PresenceText(friend.Presence));
                presence.AddToClassList("friend-presence");
                info.Add(presence);
                row.Add(info);

                var invite = new Button { text = "Invite", tooltip = "Invites require online multiplayer." };
                invite.AddToClassList("chip");
                invite.SetEnabled(_friends.IsOnline && friend.Presence == FriendPresence.Online);
                row.Add(invite);

                string name = friend.DisplayName;
                var remove = new Button(() => _friends.RemoveFriend(name)) { text = "×", tooltip = "Remove friend" };
                remove.AddToClassList("icon-button");
                row.Add(remove);

                _friendsScroll.Add(row);
            }
        }

        private static string PresenceText(FriendPresence presence)
        {
            switch (presence)
            {
                case FriendPresence.Online:
                    return "Online";
                case FriendPresence.InMatch:
                    return "In a match";
                case FriendPresence.Offline:
                    return "Offline";
                default:
                    return "Status unknown (offline mode)";
            }
        }

        // ---------------------------------------------------------------- Matchmaking

        private void SelectMode(GameMode mode)
        {
            _selectedMode = mode;
        }

        private void FindMatch()
        {
            if (_loadingMatch)
            {
                return;
            }

            _overlay.RemoveFromClassList(HiddenClass);
            _overlayTitle.text = "FINDING MATCH";
            _cancelSearchButton.SetEnabled(true);
            _matchmaking.StartSearch(_selectedMode, _profiles.DisplayName);
        }

        private void OnMatchmakingStateChanged(MatchmakingState state, string message)
        {
            if (_overlayStatus != null)
            {
                _overlayStatus.text = message;
            }

            if (state == MatchmakingState.Cancelled || state == MatchmakingState.Failed)
            {
                _overlay?.AddToClassList(HiddenClass);
            }
        }

        private void OnMatchFound(MatchSettings settings)
        {
            _loadingMatch = true;
            _overlayTitle.text = "MATCH FOUND";
            _overlayStatus.text = $"{settings.Mode.DisplayName()} · loading arena (seed {settings.Seed})...";
            _cancelSearchButton.SetEnabled(false);

            MatchSession.Begin(settings);
            SceneManager.LoadSceneAsync(SceneNames.Arena);
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------------------------------------------------------------- Preview rotation

        private void OnPreviewPointerDown(PointerDownEvent evt)
        {
            _dragging = true;
            _previewArea.CapturePointer(evt.pointerId);
        }

        private void OnPreviewPointerMove(PointerMoveEvent evt)
        {
            if (_dragging && _previewTurntable != null)
            {
                _previewTurntable.Rotate(0f, -evt.deltaPosition.x * _dragDegreesPerPixel, 0f, Space.World);
            }
        }

        private void OnPreviewPointerUp(PointerUpEvent evt)
        {
            _dragging = false;
            _previewArea.ReleasePointer(evt.pointerId);
        }
    }
}
