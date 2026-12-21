using Arena.Core.Events;
using Arena.Gameplay.Characters;
using Arena.Gameplay.InputHandling;
using Arena.Gameplay.Match;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Arena.UI.InGame
{
    /// <summary>
    /// In-match UI: a minimal HUD (mode, match time, arena seed) and the match menu (Esc)
    /// with Resume and Leave Match. The world keeps running while the menu is open (multiplayer-friendly).
    /// </summary>
    public sealed class InGameUIController : MonoBehaviour
    {
        private const string HiddenClass = "hidden";

        [SerializeField] private UIDocument _document;
        [SerializeField] private MatchBootstrap _match;

        private PlayerInputReader _input;
        private VisualElement _menu;
        private Label _modeLabel;
        private Label _timeLabel;
        private Label _seedLabel;
        private bool _menuOpen;

        private void OnEnable()
        {
            EventBus<LocalPlayerSpawnedEvent>.Subscribe(OnLocalPlayerSpawned);
            EventBus<MatchStartedEvent>.Subscribe(OnMatchStarted);
        }

        private void OnDisable()
        {
            EventBus<LocalPlayerSpawnedEvent>.Unsubscribe(OnLocalPlayerSpawned);
            EventBus<MatchStartedEvent>.Unsubscribe(OnMatchStarted);
        }

        private void Start()
        {
            VisualElement root = _document.rootVisualElement;
            _menu = root.Q<VisualElement>("match-menu");
            _modeLabel = root.Q<Label>("hud-mode");
            _timeLabel = root.Q<Label>("hud-time");
            _seedLabel = root.Q<Label>("hud-seed");

            root.Q<Button>("resume-button").clicked += () => SetMenuOpen(false);
            root.Q<Button>("leave-button").clicked += LeaveMatch;

            _menu.AddToClassList(HiddenClass);

            if (_match != null && _match.Settings != null)
            {
                OnMatchStarted(new MatchStartedEvent(_match.Settings));
            }
        }

        private void Update()
        {
            if (_input != null && _input.PausePressed)
            {
                SetMenuOpen(!_menuOpen);
            }

            if (_match != null && _timeLabel != null)
            {
                int seconds = Mathf.FloorToInt(_match.ElapsedTime);
                _timeLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && !_menuOpen && _input != null)
            {
                _input.SetCursorLocked(true);
            }
        }

        private void OnLocalPlayerSpawned(LocalPlayerSpawnedEvent gameEvent)
        {
            _input = gameEvent.Player.InputReader;
            if (_input != null)
            {
                _input.PauseHandledExternally = true;
                _input.SetCursorLocked(true);
            }
        }

        private void OnMatchStarted(MatchStartedEvent gameEvent)
        {
            if (_modeLabel == null || gameEvent.Settings == null)
            {
                return;
            }

            _modeLabel.text = gameEvent.Settings.Mode.DisplayName().ToUpperInvariant();
            _seedLabel.text = $"Arena seed {gameEvent.Settings.Seed}";
        }

        private void SetMenuOpen(bool open)
        {
            _menuOpen = open;
            _menu.EnableInClassList(HiddenClass, !open);

            if (_input != null)
            {
                _input.GameplayInputBlocked = open;
                _input.SetCursorLocked(!open);
            }
        }

        private void LeaveMatch()
        {
            if (_input != null)
            {
                _input.GameplayInputBlocked = false;
                _input.SetCursorLocked(false);
            }

            MatchSession.End();
            SceneManager.LoadScene(SceneNames.MainMenu);
        }
    }
}
