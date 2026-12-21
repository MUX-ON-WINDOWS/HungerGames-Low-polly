using Arena.Core.Events;
using Arena.Gameplay.Characters;
using Arena.Gameplay.InputHandling;
using UnityEngine;

namespace Arena.Gameplay.CameraSystem
{
    /// <summary>
    /// Smooth third-person orbit camera with mouse/gamepad look, scroll zoom and
    /// sphere-cast collision so the camera never clips through level geometry.
    /// If no target is assigned it automatically binds to the first local player that spawns.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThirdPersonOrbitCamera : MonoBehaviour
    {
        private const int MaxCollisionHits = 16;

        [Header("Target")]
        [Tooltip("Pivot to orbit around (e.g. the player's CameraTarget child).")]
        [SerializeField] private Transform _target;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Sideways offset for an over-the-shoulder view. 0 = centered.")]
        [SerializeField] private float _shoulderOffset = 0.35f;

        [Header("Look")]
        [Tooltip("Degrees per mouse pixel.")]
        [SerializeField, Min(0f)] private float _mouseSensitivity = 0.12f;
        [Tooltip("Degrees per second at full stick deflection.")]
        [SerializeField, Min(0f)] private float _gamepadSensitivity = 160f;
        [SerializeField] private bool _invertY;
        [SerializeField, Range(-89f, 0f)] private float _minPitch = -40f;
        [SerializeField, Range(0f, 89f)] private float _maxPitch = 75f;
        [Tooltip("Rotation smoothing. Higher = more responsive, 0 = no smoothing.")]
        [SerializeField, Min(0f)] private float _rotationSharpness = 30f;

        [Header("Follow")]
        [Tooltip("How tightly the pivot follows the target. Higher = tighter.")]
        [SerializeField, Min(0.1f)] private float _followSharpness = 18f;

        [Header("Zoom")]
        [SerializeField, Min(0.5f)] private float _defaultDistance = 5f;
        [SerializeField, Min(0.5f)] private float _minDistance = 2f;
        [SerializeField, Min(0.5f)] private float _maxDistance = 9f;
        [SerializeField, Min(0.1f)] private float _zoomStep = 0.75f;
        [SerializeField, Min(0.1f)] private float _zoomSharpness = 10f;

        [Header("Collision")]
        [SerializeField] private LayerMask _collisionMask = ~0;
        [SerializeField, Min(0.01f)] private float _collisionRadius = 0.25f;
        [Tooltip("Closest the camera may get to the pivot when obstructed.")]
        [SerializeField, Min(0f)] private float _minObstructedDistance = 0.4f;
        [Tooltip("How quickly the camera moves back out after an obstruction disappears.")]
        [SerializeField, Min(0.1f)] private float _collisionRecoverySharpness = 6f;

        private readonly RaycastHit[] _hits = new RaycastHit[MaxCollisionHits];
        private float _yaw;
        private float _pitch = 15f;
        private float _smoothedYaw;
        private float _smoothedPitch;
        private float _zoomTargetDistance;
        private float _zoomDistance;
        private float _currentDistance;
        private Vector3 _pivot;
        private bool _initialized;

        public Transform Target => _target;

        private void Awake()
        {
            _zoomTargetDistance = Mathf.Clamp(_defaultDistance, _minDistance, _maxDistance);
            _zoomDistance = _zoomTargetDistance;
            _currentDistance = _zoomTargetDistance;
        }

        private void OnEnable()
        {
            EventBus<LocalPlayerSpawnedEvent>.Subscribe(OnLocalPlayerSpawned);
        }

        private void OnDisable()
        {
            EventBus<LocalPlayerSpawnedEvent>.Unsubscribe(OnLocalPlayerSpawned);
        }

        private void Start()
        {
            if (_target != null)
            {
                SnapToTarget();
            }
        }

        /// <summary>Assigns a new orbit target and input source, and snaps behind it.</summary>
        public void SetTarget(Transform target, PlayerInputReader input)
        {
            _target = target;
            _input = input;
            SnapToTarget();
        }

        private void OnLocalPlayerSpawned(LocalPlayerSpawnedEvent gameEvent)
        {
            if (_target == null && gameEvent.Player != null)
            {
                SetTarget(gameEvent.Player.CameraTarget, gameEvent.Player.InputReader);
            }
        }

        private void SnapToTarget()
        {
            if (_target == null)
            {
                return;
            }

            _yaw = _target.eulerAngles.y;
            _smoothedYaw = _yaw;
            _smoothedPitch = _pitch;
            _pivot = _target.position;
            _initialized = true;
            ApplyTransform(Time.deltaTime, snap: true);
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            if (!_initialized)
            {
                SnapToTarget();
            }

            float deltaTime = Time.deltaTime;
            ReadLookInput(deltaTime);
            ReadZoomInput();
            ApplyTransform(deltaTime, snap: false);
        }

        private void ReadLookInput(float deltaTime)
        {
            if (_input == null)
            {
                return;
            }

            Vector2 look = _input.Look;
            look *= _input.LookIsFromGamepad ? _gamepadSensitivity * deltaTime : _mouseSensitivity;

            _yaw = Mathf.Repeat(_yaw + look.x, 360f);
            _pitch = Mathf.Clamp(_pitch + (_invertY ? look.y : -look.y), _minPitch, _maxPitch);
        }

        private void ReadZoomInput()
        {
            if (_input == null)
            {
                return;
            }

            float steps = _input.ZoomSteps;
            if (steps != 0f)
            {
                _zoomTargetDistance = Mathf.Clamp(_zoomTargetDistance - steps * _zoomStep, _minDistance, _maxDistance);
            }
        }

        private void ApplyTransform(float deltaTime, bool snap)
        {
            float rotationT = snap || _rotationSharpness <= 0f ? 1f : 1f - Mathf.Exp(-_rotationSharpness * deltaTime);
            _smoothedYaw = Mathf.LerpAngle(_smoothedYaw, _yaw, rotationT);
            _smoothedPitch = Mathf.Lerp(_smoothedPitch, _pitch, rotationT);

            float followT = snap ? 1f : 1f - Mathf.Exp(-_followSharpness * deltaTime);
            _pivot = Vector3.Lerp(_pivot, _target.position, followT);

            float zoomT = snap ? 1f : 1f - Mathf.Exp(-_zoomSharpness * deltaTime);
            _zoomDistance = Mathf.Lerp(_zoomDistance, _zoomTargetDistance, zoomT);

            Quaternion rotation = Quaternion.Euler(_smoothedPitch, _smoothedYaw, 0f);
            Vector3 desiredOffset = rotation * new Vector3(_shoulderOffset, 0f, -_zoomDistance);
            float desiredDistance = desiredOffset.magnitude;
            Vector3 direction = desiredDistance > 0.0001f ? desiredOffset / desiredDistance : -transform.forward;

            float allowedDistance = ComputeAllowedDistance(_pivot, direction, desiredDistance);
            if (snap || allowedDistance < _currentDistance)
            {
                // Pull in instantly so geometry never blocks the view.
                _currentDistance = allowedDistance;
            }
            else
            {
                _currentDistance = Mathf.Lerp(_currentDistance, allowedDistance, 1f - Mathf.Exp(-_collisionRecoverySharpness * deltaTime));
            }

            transform.SetPositionAndRotation(_pivot + direction * _currentDistance, rotation);
        }

        private float ComputeAllowedDistance(Vector3 origin, Vector3 direction, float desiredDistance)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                origin, _collisionRadius, direction, _hits, desiredDistance,
                _collisionMask, QueryTriggerInteraction.Ignore);

            float closest = desiredDistance;
            Transform targetRoot = _target.root;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = _hits[i];

                // distance == 0 means the sphere started inside a collider; ignore those.
                if (hit.distance <= 0f || hit.transform.IsChildOf(targetRoot))
                {
                    continue;
                }

                closest = Mathf.Min(closest, hit.distance);
            }

            return Mathf.Clamp(closest, Mathf.Min(_minObstructedDistance, desiredDistance), desiredDistance);
        }

        private void OnValidate()
        {
            _maxDistance = Mathf.Max(_maxDistance, _minDistance);
            _defaultDistance = Mathf.Clamp(_defaultDistance, _minDistance, _maxDistance);
            _maxPitch = Mathf.Max(_maxPitch, _minPitch);
        }
    }
}
