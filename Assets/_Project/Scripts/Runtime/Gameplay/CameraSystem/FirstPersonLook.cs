using Arena.Gameplay.InputHandling;
using UnityEngine;

namespace Arena.Gameplay.CameraSystem
{
    /// <summary>
    /// First-person mouse/gamepad look. Owns the view yaw and pitch:
    /// pitch is applied to the camera pivot, yaw is handed to the character motor
    /// (via <see cref="Arena.Gameplay.Characters.PlayerCharacterController"/>) so the body turns with the view.
    /// </summary>
    [DefaultExecutionOrder(-75)]
    [DisallowMultipleComponent]
    public sealed class FirstPersonLook : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader _input;

        [Tooltip("Transform at eye height that pitches up and down (parent of the camera).")]
        [SerializeField] private Transform _cameraPivot;

        [Header("Sensitivity")]
        [Tooltip("Degrees per mouse pixel.")]
        [SerializeField, Min(0f)] private float _mouseSensitivity = 0.1f;
        [Tooltip("Degrees per second at full stick deflection.")]
        [SerializeField, Min(0f)] private float _gamepadSensitivity = 180f;
        [SerializeField] private bool _invertY;

        [Header("Limits")]
        [SerializeField, Range(-89f, 0f)] private float _minPitch = -85f;
        [SerializeField, Range(0f, 89f)] private float _maxPitch = 85f;

        private float _yaw;
        private float _pitch;

        /// <summary>Current view yaw in degrees (world space).</summary>
        public float Yaw => _yaw;

        /// <summary>Current view pitch in degrees (positive = looking down).</summary>
        public float Pitch => _pitch;

        /// <summary>Horizontal forward direction of the view.</summary>
        public Vector3 YawForward => Quaternion.Euler(0f, _yaw, 0f) * Vector3.forward;

        /// <summary>Look rotation applied this frame, in degrees (x = yaw, y = pitch). Used for weapon/arm sway.</summary>
        public Vector2 LookDeltaDegrees { get; private set; }

        public Transform CameraPivot => _cameraPivot;

        private void Awake()
        {
            if (_input == null)
            {
                _input = GetComponentInParent<PlayerInputReader>();
            }

            _yaw = transform.eulerAngles.y;
        }

        private void Update()
        {
            if (_input == null)
            {
                LookDeltaDegrees = Vector2.zero;
                return;
            }

            Vector2 look = _input.Look;
            look *= _input.LookIsFromGamepad ? _gamepadSensitivity * Time.deltaTime : _mouseSensitivity;

            float previousPitch = _pitch;
            _yaw = Mathf.Repeat(_yaw + look.x, 360f);
            _pitch = Mathf.Clamp(_pitch + (_invertY ? look.y : -look.y), _minPitch, _maxPitch);
            LookDeltaDegrees = new Vector2(look.x, _pitch - previousPitch);

            if (_cameraPivot != null)
            {
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        /// <summary>Sets the view direction instantly (spawning, cutscenes).</summary>
        public void SetView(float yaw, float pitch)
        {
            _yaw = Mathf.Repeat(yaw, 360f);
            _pitch = Mathf.Clamp(pitch, _minPitch, _maxPitch);
            if (_cameraPivot != null)
            {
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void OnValidate()
        {
            _maxPitch = Mathf.Max(_maxPitch, _minPitch);
        }
    }
}
