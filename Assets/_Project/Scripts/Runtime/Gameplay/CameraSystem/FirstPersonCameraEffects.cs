using Arena.Core.Utilities;
using Arena.Gameplay.Characters;
using UnityEngine;

namespace Arena.Gameplay.CameraSystem
{
    /// <summary>
    /// Subtle first-person camera feel: step-synchronized head bob, landing dip and a sprint FOV kick.
    /// Lives on a "CameraHolder" transform between the pitch pivot and the camera so it never
    /// interferes with look rotation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FirstPersonCameraEffects : MonoBehaviour
    {
        [SerializeField] private CharacterMotor _motor;
        [SerializeField] private Camera _camera;

        [Header("Head Bob")]
        [Tooltip("Meters of horizontal travel per full step cycle (two footsteps).")]
        [SerializeField, Min(0.1f)] private float _strideLength = 2.4f;
        [SerializeField, Min(0f)] private float _bobVertical = 0.035f;
        [SerializeField, Min(0f)] private float _bobHorizontal = 0.02f;
        [SerializeField, Min(0f)] private float _bobRoll = 0.4f;

        [Header("Landing")]
        [SerializeField, Min(0f)] private float _landingKick = 0.06f;

        [Header("Field Of View")]
        [SerializeField, Range(40f, 110f)] private float _baseFieldOfView = 75f;
        [SerializeField, Range(0f, 30f)] private float _sprintFieldOfViewBonus = 8f;
        [SerializeField, Min(0.1f)] private float _fieldOfViewSharpness = 6f;

        private SpringVector3 _landingSpring;
        private Vector3 _restLocalPosition;
        private float _bobWeight;

        private void Awake()
        {
            _restLocalPosition = transform.localPosition;
            if (_motor == null)
            {
                _motor = GetComponentInParent<CharacterMotor>();
            }

            if (_camera == null)
            {
                _camera = GetComponentInChildren<Camera>();
            }

            if (_camera != null)
            {
                _camera.fieldOfView = _baseFieldOfView;
            }
        }

        private void OnEnable()
        {
            if (_motor != null)
            {
                _motor.Landed += OnLanded;
            }
        }

        private void OnDisable()
        {
            if (_motor != null)
            {
                _motor.Landed -= OnLanded;
            }
        }

        private void LateUpdate()
        {
            if (_motor == null)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            float walkSpeed = Mathf.Max(0.1f, _motor.Settings.WalkSpeed);
            float targetWeight = _motor.IsGrounded ? Mathf.Clamp01(_motor.HorizontalSpeed / walkSpeed) : 0f;
            _bobWeight = Mathf.Lerp(_bobWeight, targetWeight, 1f - Mathf.Exp(-10f * deltaTime));

            float phase = _motor.GroundDistanceTravelled / _strideLength * Mathf.PI * 2f;
            float sprintScale = _motor.IsSprinting ? 1.4f : 1f;

            // Vertical bob twice per stride (each footstep), horizontal once per stride.
            Vector3 bob = new Vector3(
                Mathf.Sin(phase) * _bobHorizontal,
                -Mathf.Abs(Mathf.Sin(phase)) * _bobVertical,
                0f) * (_bobWeight * sprintScale);

            Vector3 landing = _landingSpring.Update(Vector3.zero, 160f, 16f, deltaTime);

            transform.localPosition = _restLocalPosition + bob + landing;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * _bobRoll * _bobWeight * sprintScale);

            if (_camera != null)
            {
                float targetFov = _baseFieldOfView + (_motor.IsSprinting && _motor.HorizontalSpeed > walkSpeed ? _sprintFieldOfViewBonus : 0f);
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, targetFov, 1f - Mathf.Exp(-_fieldOfViewSharpness * deltaTime));
            }
        }

        private void OnLanded()
        {
            // The motor still reports the fall speed at the moment of landing.
            float impact = Mathf.Clamp01(-_motor.Velocity.y / 15f);
            _landingSpring.AddImpulse(Vector3.down * (_landingKick * 12f * impact));
        }
    }
}
