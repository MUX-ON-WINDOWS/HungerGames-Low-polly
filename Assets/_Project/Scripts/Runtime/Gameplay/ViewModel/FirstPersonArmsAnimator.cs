using Arena.Core.Utilities;
using Arena.Gameplay.CameraSystem;
using Arena.Gameplay.Characters;
using Arena.Gameplay.InputHandling;
using UnityEngine;

namespace Arena.Gameplay.ViewModel
{
    /// <summary>
    /// Procedurally animates the first-person arms (view model): idle breathing, step-synchronized
    /// walk swing, sprint pumping, look sway, jump/land reactions, crouch tuck, plus punch and grab actions.
    /// Locomotion layers are smoothed with damped springs; actions are layered on top as fast curves.
    /// Designed so a rigged arm model with an Animator can replace it later without touching gameplay code.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstPersonArmsAnimator : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterMotor _motor;
        [SerializeField] private FirstPersonLook _look;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Shoulder pivot of the left arm (the arm geometry extends along local +Z).")]
        [SerializeField] private Transform _leftArm;
        [Tooltip("Shoulder pivot of the right arm (the arm geometry extends along local +Z).")]
        [SerializeField] private Transform _rightArm;

        [Header("Locomotion")]
        [Tooltip("Meters of travel per full stride (two footsteps). Keep equal to the camera head bob.")]
        [SerializeField, Min(0.1f)] private float _strideLength = 2.4f;
        [SerializeField, Min(0f)] private float _walkBob = 0.012f;
        [SerializeField, Min(0f)] private float _walkSwingDegrees = 7f;
        [SerializeField, Min(0f)] private float _sprintSwingDegrees = 30f;
        [SerializeField, Min(0f)] private float _breathingAmount = 0.004f;

        [Header("Look Sway")]
        [Tooltip("Sway impulse per degree of view rotation.")]
        [SerializeField, Min(0f)] private float _swayImpulse = 5f;
        [SerializeField, Min(0f)] private float _maxSwayDegrees = 8f;

        [Header("Springs")]
        [SerializeField, Min(1f)] private float _positionStiffness = 180f;
        [SerializeField, Min(0f)] private float _positionDamping = 18f;
        [SerializeField, Min(1f)] private float _rotationStiffness = 140f;
        [SerializeField, Min(0f)] private float _rotationDamping = 15f;

        [Header("Actions")]
        [SerializeField, Min(0.05f)] private float _punchDuration = 0.4f;
        [SerializeField, Min(0.05f)] private float _grabDuration = 0.45f;

        private struct ArmState
        {
            public Transform Transform;
            public float Side; // +1 right, -1 left
            public Vector3 RestPosition;
            public Quaternion RestRotation;
            public SpringVector3 Position;
            public SpringVector3 Rotation;
            public float PunchStartTime;
        }

        private ArmState _leftState;
        private ArmState _rightState;
        private SpringVector3 _rootPosition;
        private SpringVector3 _rootRotation;
        private Vector3 _rootRestPosition;
        private Quaternion _rootRestRotation;

        private float _moveWeight;
        private float _sprintWeight;
        private float _crouchWeight;
        private float _airWeight;
        private float _grabStartTime = float.NegativeInfinity;
        private bool _nextPunchIsRight = true;

        private void Awake()
        {
            if (_motor == null)
            {
                _motor = GetComponentInParent<CharacterMotor>();
            }

            if (_look == null)
            {
                _look = GetComponentInParent<FirstPersonLook>();
            }

            if (_input == null)
            {
                _input = GetComponentInParent<PlayerInputReader>();
            }

            _rootRestPosition = transform.localPosition;
            _rootRestRotation = transform.localRotation;
            _leftState = CreateArmState(_leftArm, -1f);
            _rightState = CreateArmState(_rightArm, 1f);
        }

        private void OnEnable()
        {
            if (_motor != null)
            {
                _motor.Jumped += OnJumped;
                _motor.Landed += OnLanded;
            }
        }

        private void OnDisable()
        {
            if (_motor != null)
            {
                _motor.Jumped -= OnJumped;
                _motor.Landed -= OnLanded;
            }
        }

        /// <summary>Plays a punch with the next hand (alternating).</summary>
        public void PlayPunch()
        {
            if (_nextPunchIsRight)
            {
                _rightState.PunchStartTime = Time.time;
            }
            else
            {
                _leftState.PunchStartTime = Time.time;
            }

            _nextPunchIsRight = !_nextPunchIsRight;
        }

        /// <summary>Plays a reach-and-grab with the right hand (picking up, opening, interacting).</summary>
        public void PlayGrab()
        {
            _grabStartTime = Time.time;
        }

        private void LateUpdate()
        {
            if (_motor == null || _motor.Settings == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            ReadActions();
            UpdateWeights(deltaTime);

            float phase = _motor.GroundDistanceTravelled / _strideLength * Mathf.PI * 2f;
            AnimateRoot(phase, deltaTime);
            AnimateArm(ref _rightState, phase, deltaTime);
            AnimateArm(ref _leftState, phase, deltaTime);
        }

        private void ReadActions()
        {
            if (_input == null)
            {
                return;
            }

            if (_input.AttackPressed)
            {
                PlayPunch();
            }

            if (_input.InteractPressed)
            {
                PlayGrab();
            }
        }

        private void UpdateWeights(float deltaTime)
        {
            float walkSpeed = Mathf.Max(0.1f, _motor.Settings.WalkSpeed);
            bool grounded = _motor.IsGrounded;
            bool sprinting = _motor.IsSprinting && _motor.HorizontalSpeed > walkSpeed * 1.05f;

            _moveWeight = Smooth(_moveWeight, grounded ? Mathf.Clamp01(_motor.HorizontalSpeed / walkSpeed) : 0f, 8f, deltaTime);
            _sprintWeight = Smooth(_sprintWeight, grounded && sprinting ? 1f : 0f, 7f, deltaTime);
            _crouchWeight = Smooth(_crouchWeight, _motor.IsCrouching ? 1f : 0f, 8f, deltaTime);
            _airWeight = Smooth(_airWeight, grounded ? 0f : 1f, 6f, deltaTime);
        }

        private void AnimateRoot(float phase, float deltaTime)
        {
            float walkOnly = _moveWeight * (1f - _sprintWeight);

            Vector3 targetPosition = new Vector3(
                Mathf.Sin(phase) * _walkBob * 1.2f * _moveWeight,
                -Mathf.Abs(Mathf.Cos(phase)) * _walkBob * _moveWeight
                    + Mathf.Sin(Time.time * 1.7f) * _breathingAmount * (1f - _moveWeight)
                    - _crouchWeight * 0.02f
                    - _sprintWeight * 0.03f,
                -_sprintWeight * 0.04f);

            Vector3 targetRotation = new Vector3(
                -_airWeight * 4f + Mathf.Sin(Time.time * 1.7f + 0.6f) * 0.4f * (1f - _moveWeight),
                0f,
                _crouchWeight * 3f + Mathf.Sin(phase) * 1.2f * walkOnly);

            // Look sway: arms lag behind view rotation.
            if (_look != null)
            {
                Vector2 lookDelta = _look.LookDeltaDegrees;
                _rootRotation.AddImpulse(new Vector3(-lookDelta.y, -lookDelta.x, lookDelta.x * 0.6f) * _swayImpulse);
            }

            _rootPosition.Update(targetPosition, _positionStiffness, _positionDamping, deltaTime);
            _rootRotation.Update(targetRotation, _rotationStiffness, _rotationDamping, deltaTime);
            _rootRotation.Value = ClampComponents(_rootRotation.Value, _maxSwayDegrees);

            transform.localPosition = _rootRestPosition + _rootPosition.Value;
            transform.localRotation = _rootRestRotation * Quaternion.Euler(_rootRotation.Value);
        }

        private void AnimateArm(ref ArmState arm, float phase, float deltaTime)
        {
            if (arm.Transform == null)
            {
                return;
            }

            float side = arm.Side;
            float swing = Mathf.Sin(phase) * side; // Arms alternate, like real walking.
            float walkOnly = _moveWeight * (1f - _sprintWeight);

            // Walking: gentle forward/back swing.
            Vector3 position = new Vector3(0f, swing * 0.012f, swing * 0.02f) * walkOnly;
            Vector3 rotation = new Vector3(swing * _walkSwingDegrees, 0f, 0f) * walkOnly;

            // Sprinting: arms lower, tuck inwards and pump strongly.
            position += new Vector3(-side * 0.03f, -0.06f + swing * 0.05f, -0.05f + swing * 0.06f) * _sprintWeight;
            rotation += new Vector3(swing * _sprintSwingDegrees - 8f, -side * 10f, -side * 15f) * _sprintWeight;

            // Airborne: arms spread slightly for balance.
            position += new Vector3(side * 0.02f, 0.03f, 0f) * _airWeight;
            rotation += new Vector3(-10f, side * 8f, side * 10f) * _airWeight;

            // Crouching: arms pulled in.
            position += new Vector3(-side * 0.015f, 0.01f, -0.02f) * _crouchWeight;

            arm.Position.Update(position, _positionStiffness, _positionDamping, deltaTime);
            arm.Rotation.Update(rotation, _rotationStiffness, _rotationDamping, deltaTime);

            // Fast actions are layered on top without spring lag.
            GetActionOffsets(ref arm, out Vector3 actionPosition, out Vector3 actionRotation);

            arm.Transform.localPosition = arm.RestPosition + arm.Position.Value + actionPosition;
            arm.Transform.localRotation = arm.RestRotation * Quaternion.Euler(arm.Rotation.Value + actionRotation);
        }

        private void GetActionOffsets(ref ArmState arm, out Vector3 position, out Vector3 rotation)
        {
            position = Vector3.zero;
            rotation = Vector3.zero;
            float side = arm.Side;

            float punch = (Time.time - arm.PunchStartTime) / _punchDuration;
            if (punch >= 0f && punch < 1f)
            {
                // Wind-up (pull back), strike (extend), recover.
                float strike;
                if (punch < 0.15f)
                {
                    strike = -0.3f * Mathf.SmoothStep(0f, 1f, punch / 0.15f);
                }
                else if (punch < 0.35f)
                {
                    strike = Mathf.Lerp(-0.3f, 1f, Mathf.SmoothStep(0f, 1f, (punch - 0.15f) / 0.2f));
                }
                else
                {
                    strike = Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (punch - 0.35f) / 0.65f));
                }

                float extend = Mathf.Max(0f, strike);
                position += new Vector3(-side * 0.07f * extend, 0.05f * extend, 0.24f * strike);
                rotation += new Vector3(-10f * strike, -side * 14f * extend, -side * 25f * extend);
            }

            if (side > 0f)
            {
                float grab = (Time.time - _grabStartTime) / _grabDuration;
                if (grab >= 0f && grab < 1f)
                {
                    float reach = Mathf.Sin(grab * Mathf.PI);
                    position += new Vector3(-0.05f, 0.06f, 0.16f) * reach;
                    rotation += new Vector3(-18f, -8f, 10f) * reach;
                }
            }
        }

        private void OnJumped()
        {
            // Arms lag downwards when the body launches up.
            _rootPosition.AddImpulse(Vector3.down * 0.35f);
            _rootRotation.AddImpulse(new Vector3(60f, 0f, 0f));
        }

        private void OnLanded()
        {
            float impact = Mathf.Clamp01(-_motor.Velocity.y / 15f);
            _rootPosition.AddImpulse(Vector3.down * (0.1f + 0.6f * impact));
            _rootRotation.AddImpulse(new Vector3(30f + 120f * impact, 0f, 0f));
        }

        private static ArmState CreateArmState(Transform arm, float side)
        {
            return new ArmState
            {
                Transform = arm,
                Side = side,
                RestPosition = arm != null ? arm.localPosition : Vector3.zero,
                RestRotation = arm != null ? arm.localRotation : Quaternion.identity,
                PunchStartTime = float.NegativeInfinity,
            };
        }

        private static float Smooth(float current, float target, float sharpness, float deltaTime)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-sharpness * deltaTime));
        }

        private static Vector3 ClampComponents(Vector3 value, float limit)
        {
            return new Vector3(
                Mathf.Clamp(value.x, -limit, limit),
                Mathf.Clamp(value.y, -limit, limit),
                Mathf.Clamp(value.z, -limit, limit));
        }
    }
}
