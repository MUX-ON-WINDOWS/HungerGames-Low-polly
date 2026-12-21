using System;
using UnityEngine;

namespace Arena.Gameplay.Characters
{
    /// <summary>
    /// Stamina pool used by sprinting, jumping and (later) combat and climbing.
    /// When stamina is fully drained the character becomes exhausted and cannot sprint
    /// until stamina has recovered past <see cref="_recoverThreshold"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Stamina : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float _maxStamina = 100f;
        [SerializeField, Min(0f)] private float _regenPerSecond = 16f;
        [Tooltip("Seconds after the last use before regeneration starts.")]
        [SerializeField, Min(0f)] private float _regenDelay = 1f;
        [Tooltip("After exhaustion, stamina must climb back to this value before sprinting is allowed again.")]
        [SerializeField, Min(0f)] private float _recoverThreshold = 25f;

        private float _current;
        private float _lastUseTime = float.NegativeInfinity;

        /// <summary>Raised with (current, max) whenever the value changes.</summary>
        public event Action<float, float> Changed;

        public float Current => _current;
        public float Max => _maxStamina;
        public float Normalized => _maxStamina > 0f ? _current / _maxStamina : 0f;
        public bool IsExhausted { get; private set; }

        private void Awake()
        {
            _current = _maxStamina;
        }

        private void Update()
        {
            if (_current >= _maxStamina || Time.time < _lastUseTime + _regenDelay)
            {
                return;
            }

            SetCurrent(_current + _regenPerSecond * Time.deltaTime);

            if (IsExhausted && _current >= _recoverThreshold)
            {
                IsExhausted = false;
            }
        }

        /// <summary>Consumes a fixed amount only if enough stamina is available (e.g. a jump).</summary>
        public bool TryConsume(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }

            if (IsExhausted || _current < amount)
            {
                return false;
            }

            Drain(amount);
            return true;
        }

        /// <summary>Continuously drains stamina (e.g. sprinting). Becomes exhausted at zero.</summary>
        public void Drain(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            _lastUseTime = Time.time;
            SetCurrent(_current - amount);

            if (_current <= 0f)
            {
                IsExhausted = true;
            }
        }

        /// <summary>Instantly restores stamina (e.g. food or potions in later phases).</summary>
        public void Restore(float amount)
        {
            SetCurrent(_current + Mathf.Max(0f, amount));
            if (IsExhausted && _current >= _recoverThreshold)
            {
                IsExhausted = false;
            }
        }

        private void SetCurrent(float value)
        {
            float clamped = Mathf.Clamp(value, 0f, _maxStamina);
            if (Mathf.Approximately(clamped, _current))
            {
                _current = clamped;
                return;
            }

            _current = clamped;
            Changed?.Invoke(_current, _maxStamina);
        }

        private void OnValidate()
        {
            _recoverThreshold = Mathf.Min(_recoverThreshold, _maxStamina);
        }
    }
}
