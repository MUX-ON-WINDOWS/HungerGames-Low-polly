using UnityEngine;

namespace Arena.Gameplay.Characters
{
    /// <summary>
    /// Keeps the placeholder body and the camera pivot in sync with the motor's capsule height
    /// (crouching). Will be replaced by animation-driven poses in Phase 3.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterBodyAdjuster : MonoBehaviour
    {
        [SerializeField] private CharacterMotor _motor;

        [Tooltip("Visual root that is scaled vertically with the capsule height (placeholder only).")]
        [SerializeField] private Transform _bodyVisual;

        [Tooltip("Camera pivot that is moved to a fixed fraction of the capsule height.")]
        [SerializeField] private Transform _cameraTarget;

        [SerializeField, Range(0.5f, 1f)] private float _cameraTargetHeightRatio = 0.9f;

        private Vector3 _initialVisualScale = Vector3.one;

        private void Awake()
        {
            if (_motor == null)
            {
                _motor = GetComponent<CharacterMotor>();
            }

            if (_bodyVisual != null)
            {
                _initialVisualScale = _bodyVisual.localScale;
            }
        }

        private void LateUpdate()
        {
            if (_motor == null || _motor.Settings == null)
            {
                return;
            }

            float ratio = _motor.CurrentHeight / _motor.Settings.StandingHeight;

            if (_bodyVisual != null)
            {
                _bodyVisual.localScale = new Vector3(_initialVisualScale.x, _initialVisualScale.y * ratio, _initialVisualScale.z);
            }

            if (_cameraTarget != null)
            {
                Vector3 local = _cameraTarget.localPosition;
                local.y = _motor.CurrentHeight * _cameraTargetHeightRatio;
                _cameraTarget.localPosition = local;
            }
        }
    }
}
