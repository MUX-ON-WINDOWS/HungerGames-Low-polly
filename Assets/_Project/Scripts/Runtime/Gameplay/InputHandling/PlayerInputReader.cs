using UnityEngine;
using UnityEngine.InputSystem;

namespace Arena.Gameplay.InputHandling
{
    /// <summary>
    /// Reads the local player's input from an <see cref="InputActionAsset"/> and exposes it as
    /// simple, frame-based values. Gameplay code never talks to the Input System directly;
    /// it only reads from this component. This keeps rebinding, UI blocking and future
    /// network input in one place.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        private const string MoveActionName = "Move";
        private const string LookActionName = "Look";
        private const string ZoomActionName = "Zoom";
        private const string SprintActionName = "Sprint";
        private const string JumpActionName = "Jump";
        private const string CrouchActionName = "Crouch";
        private const string InteractActionName = "Interact";
        private const string PauseActionName = "Pause";
        private const string AttackActionName = "Attack";

        [Tooltip("Input actions asset containing the gameplay action map.")]
        [SerializeField] private InputActionAsset _actions;

        [SerializeField] private string _actionMapName = "Player";

        [Tooltip("Lock and hide the mouse cursor when play starts.")]
        [SerializeField] private bool _lockCursorOnStart = true;

        [Tooltip("Speed multiplier for continuous (gamepad) zoom input, in zoom steps per second.")]
        [SerializeField, Min(0f)] private float _gamepadZoomStepsPerSecond = 3f;

        private InputActionAsset _runtimeActions;
        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _zoom;
        private InputAction _sprint;
        private InputAction _jump;
        private InputAction _crouch;
        private InputAction _interact;
        private InputAction _pause;
        private InputAction _attack;
        private int _cursorCapturedFrame = -1;

        /// <summary>Movement input in the range [-1, 1] on both axes (x = strafe, y = forward).</summary>
        public Vector2 Move => IsReady ? Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f) : Vector2.zero;

        /// <summary>
        /// Raw look input. For a mouse this is a pixel delta for this frame; for a gamepad it is
        /// a stick deflection in [-1, 1] that must be multiplied by delta time. Check <see cref="LookIsFromGamepad"/>.
        /// Returns zero for mouse input while the cursor is unlocked.
        /// </summary>
        public Vector2 Look
        {
            get
            {
                if (!IsReady)
                {
                    return Vector2.zero;
                }

                if (!LookIsFromGamepad && !IsCursorLocked)
                {
                    return Vector2.zero;
                }

                return _look.ReadValue<Vector2>();
            }
        }

        public bool LookIsFromGamepad => IsReady && IsFromGamepad(_look);

        /// <summary>Zoom input in "steps" for this frame. Positive = zoom in.</summary>
        public float ZoomSteps
        {
            get
            {
                if (!IsReady)
                {
                    return 0f;
                }

                float value = _zoom.ReadValue<float>();
                if (Mathf.Abs(value) < 0.01f)
                {
                    return 0f;
                }

                bool fromGamepad = IsFromGamepad(_zoom);
                return fromGamepad
                    ? value * _gamepadZoomStepsPerSecond * Time.deltaTime
                    : Mathf.Sign(value); // One mouse wheel notch = one step, independent of OS scroll scaling.
            }
        }

        public bool SprintHeld => IsReady && _sprint.IsPressed();
        public bool JumpPressed => IsReady && _jump.WasPressedThisFrame();
        public bool CrouchPressed => IsReady && _crouch.WasPressedThisFrame();
        public bool CrouchHeld => IsReady && _crouch.IsPressed();
        public bool InteractPressed => IsReady && _interact.WasPressedThisFrame();
        public bool PausePressed => IsMapEnabled && _pause.WasPressedThisFrame();

        /// <summary>
        /// Primary action (attack / use). Ignored while the cursor is free and on the click that captures the cursor.
        /// </summary>
        public bool AttackPressed => IsReady && _attack.WasPressedThisFrame()
            && (IsCursorLocked || IsFromGamepad(_attack)) && Time.frameCount != _cursorCapturedFrame;

        public bool IsCursorLocked => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>
        /// When true (e.g. a pause menu is open) all gameplay input reads as neutral.
        /// <see cref="PausePressed"/> keeps working so the menu can be closed again.
        /// </summary>
        public bool GameplayInputBlocked { get; set; }

        /// <summary>
        /// When true, a menu owns the cursor and the Pause button; the reader no longer
        /// releases/captures the cursor by itself.
        /// </summary>
        public bool PauseHandledExternally { get; set; }

        private bool IsReady => _map != null && _map.enabled && !GameplayInputBlocked;
        private bool IsMapEnabled => _map != null && _map.enabled;

        private void Awake()
        {
            if (_actions == null)
            {
                Debug.LogError($"[{nameof(PlayerInputReader)}] No InputActionAsset assigned on '{name}'. Input is disabled.", this);
                enabled = false;
                return;
            }

            // Each reader gets its own copy so several local players (or rebinding) never share state.
            _runtimeActions = Instantiate(_actions);
            _map = _runtimeActions.FindActionMap(_actionMapName, throwIfNotFound: true);

            _move = _map.FindAction(MoveActionName, throwIfNotFound: true);
            _look = _map.FindAction(LookActionName, throwIfNotFound: true);
            _zoom = _map.FindAction(ZoomActionName, throwIfNotFound: true);
            _sprint = _map.FindAction(SprintActionName, throwIfNotFound: true);
            _jump = _map.FindAction(JumpActionName, throwIfNotFound: true);
            _crouch = _map.FindAction(CrouchActionName, throwIfNotFound: true);
            _interact = _map.FindAction(InteractActionName, throwIfNotFound: true);
            _pause = _map.FindAction(PauseActionName, throwIfNotFound: true);
            _attack = _map.FindAction(AttackActionName, throwIfNotFound: true);
        }

        private void OnEnable()
        {
            _map?.Enable();
        }

        private void Start()
        {
            if (_lockCursorOnStart)
            {
                SetCursorLocked(true);
            }
        }

        private void Update()
        {
            if (!IsReady || PauseHandledExternally)
            {
                return;
            }

            // Prototype behaviour: Pause releases the cursor, a left click captures it again.
            // A real pause menu (Phase 10) will take over this responsibility.
            if (PausePressed && IsCursorLocked)
            {
                SetCursorLocked(false);
            }
            else if (!IsCursorLocked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
                _cursorCapturedFrame = Time.frameCount;
            }
        }

        private void OnDisable()
        {
            _map?.Disable();
        }

        private void OnDestroy()
        {
            if (_runtimeActions != null)
            {
                Destroy(_runtimeActions);
            }
        }

        private static bool IsFromGamepad(InputAction action)
        {
            return action.activeControl != null && action.activeControl.device is Gamepad;
        }

        public void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
