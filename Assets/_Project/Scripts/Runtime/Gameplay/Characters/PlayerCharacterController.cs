using Arena.Core.Events;
using Arena.Gameplay.CameraSystem;
using Arena.Gameplay.InputHandling;
using UnityEngine;

namespace Arena.Gameplay.Characters
{
    /// <summary>
    /// Translates local player input into a <see cref="CharacterInputState"/> for the
    /// <see cref="CharacterMotor"/>.
    /// First person (a <see cref="FirstPersonLook"/> is assigned): movement is relative to the view yaw
    /// and the body always faces the view. Otherwise: movement is relative to the active camera (third person).
    /// AI participants will use their own "brain" component that feeds the same motor.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(CharacterMotor))]
    [DisallowMultipleComponent]
    public sealed class PlayerCharacterController : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;

        [Tooltip("First-person look. When assigned, the player is controlled in first person.")]
        [SerializeField] private FirstPersonLook _firstPersonLook;

        [Tooltip("Camera used for camera-relative movement. Falls back to Camera.main.")]
        [SerializeField] private Transform _cameraTransform;

        [Tooltip("Camera pivot the orbit camera should follow (usually a child at head height).")]
        [SerializeField] private Transform _cameraTarget;

        [Tooltip("If enabled, the crouch button toggles crouching; otherwise it must be held.")]
        [SerializeField] private bool _crouchIsToggle = true;

        private CharacterMotor _motor;
        private bool _crouchToggled;

        public PlayerInputReader InputReader => _input;
        public CharacterMotor Motor => _motor;
        public bool IsFirstPerson => _firstPersonLook != null;
        public Transform CameraTarget => _cameraTarget != null ? _cameraTarget : transform;

        private void Awake()
        {
            _motor = GetComponent<CharacterMotor>();
            if (_input == null)
            {
                _input = GetComponent<PlayerInputReader>();
            }

            if (_firstPersonLook == null)
            {
                _firstPersonLook = GetComponent<FirstPersonLook>();
            }
        }

        private void Start()
        {
            ResolveCamera();
            EventBus<LocalPlayerSpawnedEvent>.Raise(new LocalPlayerSpawnedEvent(this));
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            if (_cameraTransform == null)
            {
                ResolveCamera();
            }

            if (_input.CrouchPressed)
            {
                _crouchToggled = !_crouchToggled;
            }

            // Jumping or sprinting cancels a toggled crouch, which feels natural.
            if (_crouchToggled && (_input.JumpPressed || _input.SprintHeld))
            {
                _crouchToggled = false;
            }

            Vector3 moveDirection;
            Vector3 facingDirection = Vector3.zero;
            bool sprint = _input.SprintHeld;
            if (IsFirstPerson)
            {
                Vector3 forward = _firstPersonLook.YawForward;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                Vector2 move = _input.Move;
                moveDirection = Vector3.ClampMagnitude(forward * move.y + right * move.x, 1f);
                facingDirection = forward;

                // First person: you can only sprint forwards (or diagonally forwards).
                sprint &= move.y > 0.1f;
            }
            else
            {
                moveDirection = GetCameraRelativeDirection(_input.Move);
            }

            var state = new CharacterInputState
            {
                MoveDirection = moveDirection,
                FacingDirection = facingDirection,
                Sprint = sprint,
                JumpRequested = _input.JumpPressed,
                Crouch = _crouchIsToggle ? _crouchToggled : _input.CrouchHeld,
            };

            _motor.SetInput(state);
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.0001f)
            {
                return Vector3.zero;
            }

            Transform reference = _cameraTransform != null ? _cameraTransform : transform;
            Vector3 forward = Vector3.ProjectOnPlane(reference.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.0001f)
            {
                // Camera looks straight down/up: use its up vector instead.
                forward = Vector3.ProjectOnPlane(reference.up, Vector3.up).normalized;
            }

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        private void ResolveCamera()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null)
            {
                _cameraTransform = mainCamera.transform;
            }
        }
    }
}
