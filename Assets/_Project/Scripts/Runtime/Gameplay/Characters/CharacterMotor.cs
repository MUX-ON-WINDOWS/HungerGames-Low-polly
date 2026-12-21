using System;
using UnityEngine;

namespace Arena.Gameplay.Characters
{
    /// <summary>
    /// Physics-light movement for any humanoid participant (player, AI, later networked).
    /// Consumes a <see cref="CharacterInputState"/> each frame and moves a <see cref="CharacterController"/>:
    /// walking, sprinting (stamina based), jumping with coyote time and jump buffering, and crouching
    /// with a head-room check before standing up.
    /// The transform pivot is at the character's feet.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public sealed class CharacterMotor : MonoBehaviour
    {
        private const float MinMoveInput = 0.01f;
        private const int MaxProbeHits = 8;

        [SerializeField] private CharacterMotorSettings _settings;

        [Tooltip("Optional. Without stamina the character can sprint and jump freely.")]
        [SerializeField] private Stamina _stamina;

        private CharacterController _controller;
        private CharacterInputState _input;
        private Vector3 _horizontalVelocity;
        private float _verticalSpeed;
        private float _lastGroundedTime = float.NegativeInfinity;
        private float _lastJumpRequestTime = float.NegativeInfinity;
        private float _currentHeight;
        private bool _wasGrounded;
        private readonly RaycastHit[] _probeHits = new RaycastHit[MaxProbeHits];

        public event Action Jumped;
        public event Action Landed;

        public CharacterMotorSettings Settings => _settings;
        public bool IsGrounded { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public float CurrentHeight => _currentHeight;
        public Vector3 Velocity => _horizontalVelocity + Vector3.up * _verticalSpeed;
        public float HorizontalSpeed => _horizontalVelocity.magnitude;

        /// <summary>
        /// Total horizontal distance moved while grounded. Drives step-synchronized effects
        /// (head bob, arm swing, footstep sounds) independent of frame rate.
        /// </summary>
        public float GroundDistanceTravelled { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (_settings == null)
            {
                Debug.LogWarning($"[{nameof(CharacterMotor)}] No settings assigned on '{name}', using defaults.", this);
                _settings = ScriptableObject.CreateInstance<CharacterMotorSettings>();
            }

            if (_stamina == null)
            {
                _stamina = GetComponent<Stamina>();
            }

            _currentHeight = _settings.StandingHeight;
            ApplyCapsule(_currentHeight);
        }

        /// <summary>Sets the movement intent for the current frame.</summary>
        public void SetInput(in CharacterInputState input)
        {
            _input = input;
            if (input.JumpRequested)
            {
                _lastJumpRequestTime = Time.time;
            }
        }

        /// <summary>Instantly moves the character (spawning, respawning). Resets velocity.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _verticalSpeed = 0f;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            UpdateGrounding();
            UpdateCrouch(deltaTime);
            UpdateHorizontalVelocity(deltaTime);
            UpdateVerticalVelocity(deltaTime);
            UpdateFacing(deltaTime);

            Vector3 positionBefore = transform.position;
            CollisionFlags flags = _controller.Move((_horizontalVelocity + Vector3.up * _verticalSpeed) * deltaTime);

            if (IsGrounded)
            {
                Vector3 moved = transform.position - positionBefore;
                moved.y = 0f;
                GroundDistanceTravelled += moved.magnitude;
            }

            // Stop upward motion when bumping the head.
            if ((flags & CollisionFlags.Above) != 0 && _verticalSpeed > 0f)
            {
                _verticalSpeed = 0f;
            }

            _input.JumpRequested = false;
        }

        private void UpdateGrounding()
        {
            IsGrounded = _controller.isGrounded;
            if (IsGrounded)
            {
                _lastGroundedTime = Time.time;
                if (!_wasGrounded)
                {
                    Landed?.Invoke();
                }
            }

            _wasGrounded = IsGrounded;
        }

        private void UpdateCrouch(float deltaTime)
        {
            if (_input.Crouch)
            {
                IsCrouching = true;
            }
            else if (IsCrouching && CanStandUp())
            {
                IsCrouching = false;
            }

            float targetHeight = IsCrouching ? _settings.CrouchHeight : _settings.StandingHeight;
            if (!Mathf.Approximately(_currentHeight, targetHeight))
            {
                _currentHeight = Mathf.MoveTowards(_currentHeight, targetHeight, _settings.CrouchTransitionSpeed * deltaTime);
                ApplyCapsule(_currentHeight);
            }
        }

        private void UpdateHorizontalVelocity(float deltaTime)
        {
            Vector3 moveDirection = _input.MoveDirection;
            moveDirection.y = 0f;
            moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);
            bool hasMoveInput = moveDirection.sqrMagnitude > MinMoveInput * MinMoveInput;

            // Sprinting keeps its speed while airborne (sprint-jumps) but only costs stamina on the ground.
            IsSprinting = hasMoveInput && _input.Sprint && !IsCrouching && CanSprint();
            if (IsSprinting && IsGrounded && _stamina != null)
            {
                _stamina.Drain(_settings.SprintStaminaPerSecond * deltaTime);
            }

            float targetSpeed = IsCrouching ? _settings.CrouchSpeed
                : IsSprinting ? _settings.SprintSpeed
                : _settings.WalkSpeed;

            Vector3 targetVelocity = moveDirection * targetSpeed;
            float sharpness = IsGrounded ? _settings.GroundAcceleration : _settings.GroundAcceleration * _settings.AirControl;

            // Frame-rate independent exponential smoothing.
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, targetVelocity, 1f - Mathf.Exp(-sharpness * deltaTime));
        }

        private void UpdateVerticalVelocity(float deltaTime)
        {
            bool jumpBuffered = Time.time - _lastJumpRequestTime <= _settings.JumpBufferTime;
            bool withinCoyoteTime = Time.time - _lastGroundedTime <= _settings.CoyoteTime;

            if (jumpBuffered && withinCoyoteTime && !IsCrouching && _verticalSpeed <= 0.01f && TryPayJump())
            {
                _verticalSpeed = Mathf.Sqrt(2f * _settings.JumpHeight * -_settings.Gravity);
                _lastJumpRequestTime = float.NegativeInfinity;
                _lastGroundedTime = float.NegativeInfinity;
                IsGrounded = false;
                Jumped?.Invoke();
                return;
            }

            if (IsGrounded && _verticalSpeed < 0f)
            {
                _verticalSpeed = _settings.GroundedGravity;
            }
            else
            {
                _verticalSpeed = Mathf.Max(_verticalSpeed + _settings.Gravity * deltaTime, _settings.TerminalVelocity);
            }
        }

        private void UpdateFacing(float deltaTime)
        {
            Vector3 facing = _input.FacingDirection;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.0001f)
            {
                // Explicit facing (first person): follow the look direction exactly, no smoothing.
                transform.rotation = Quaternion.LookRotation(facing.normalized, Vector3.up);
                return;
            }

            Vector3 planarVelocity = _horizontalVelocity;
            Vector3 desired = _input.MoveDirection;
            desired.y = 0f;

            // Face the input direction (responsive), fall back to nothing when idle.
            if (desired.sqrMagnitude < MinMoveInput * MinMoveInput || planarVelocity.sqrMagnitude < 0.01f)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(desired.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-_settings.TurnSharpness * deltaTime));
        }

        private bool CanSprint()
        {
            return _stamina == null || (!_stamina.IsExhausted && _stamina.Current > 0f);
        }

        private bool TryPayJump()
        {
            return _stamina == null || _stamina.TryConsume(_settings.JumpStaminaCost);
        }

        private bool CanStandUp()
        {
            float missingHeight = _settings.StandingHeight - _currentHeight;
            if (missingHeight <= 0.001f)
            {
                return true;
            }

            float radius = _controller.radius * 0.95f;
            Vector3 worldCenter = transform.TransformPoint(_controller.center);
            Vector3 topSphereCenter = worldCenter + Vector3.up * (_currentHeight * 0.5f - _controller.radius);

            int hitCount = Physics.SphereCastNonAlloc(
                topSphereCenter, radius, Vector3.up, _probeHits,
                missingHeight + _controller.skinWidth, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hitCollider = _probeHits[i].collider;
                if (hitCollider != _controller && !hitCollider.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        private void ApplyCapsule(float height)
        {
            _controller.height = height;
            _controller.radius = _settings.Radius;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);
        }
    }
}
