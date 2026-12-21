using UnityEngine;

namespace Arena.Gameplay.Characters.Appearance
{
    /// <summary>
    /// Lightweight idle "breathing" animation for placeholder bodies (menu preview, idle participants).
    /// Replaced by Animator-driven animation in the character animation phase.
    /// </summary>
    public sealed class ProceduralIdleAnimator : MonoBehaviour
    {
        [SerializeField] private Transform _torso;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _leftArm;
        [SerializeField] private Transform _rightArm;
        [SerializeField, Min(0f)] private float _breathsPerSecond = 0.28f;
        [SerializeField, Min(0f)] private float _armSwingDegrees = 3f;

        private Vector3 _torsoScale;
        private Quaternion _headRotation;
        private Quaternion _leftArmRotation;
        private Quaternion _rightArmRotation;
        private float _timeOffset;

        private void Awake()
        {
            if (_torso != null)
            {
                _torsoScale = _torso.localScale;
            }

            if (_head != null)
            {
                _headRotation = _head.localRotation;
            }

            if (_leftArm != null)
            {
                _leftArmRotation = _leftArm.localRotation;
            }

            if (_rightArm != null)
            {
                _rightArmRotation = _rightArm.localRotation;
            }

            // Desynchronize multiple characters.
            _timeOffset = Random.value * 10f;
        }

        private void Update()
        {
            float t = (Time.time + _timeOffset) * _breathsPerSecond * Mathf.PI * 2f;
            float breath = Mathf.Sin(t);

            if (_torso != null)
            {
                _torso.localScale = new Vector3(_torsoScale.x * (1f + breath * 0.015f), _torsoScale.y * (1f + breath * 0.01f), _torsoScale.z * (1f + breath * 0.02f));
            }

            if (_head != null)
            {
                _head.localRotation = _headRotation * Quaternion.Euler(breath * 1.5f, Mathf.Sin(t * 0.37f) * 6f, 0f);
            }

            if (_leftArm != null)
            {
                _leftArm.localRotation = _leftArmRotation * Quaternion.Euler(breath * _armSwingDegrees, 0f, -breath * _armSwingDegrees * 0.5f);
            }

            if (_rightArm != null)
            {
                _rightArm.localRotation = _rightArmRotation * Quaternion.Euler(breath * _armSwingDegrees, 0f, breath * _armSwingDegrees * 0.5f);
            }
        }
    }
}
