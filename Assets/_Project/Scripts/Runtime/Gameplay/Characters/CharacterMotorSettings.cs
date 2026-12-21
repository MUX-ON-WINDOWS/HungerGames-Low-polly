using UnityEngine;

namespace Arena.Gameplay.Characters
{
    /// <summary>
    /// Tunable movement values shared by every character that uses <see cref="CharacterMotor"/>.
    /// Create variants (e.g. heavy / agile participants) via Assets > Create > Arena > Character Motor Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterMotorSettings", menuName = "Arena/Character Motor Settings")]
    public sealed class CharacterMotorSettings : ScriptableObject
    {
        [Header("Speeds (m/s)")]
        [Min(0f)] public float WalkSpeed = 4f;
        [Min(0f)] public float SprintSpeed = 7f;
        [Min(0f)] public float CrouchSpeed = 2f;

        [Header("Responsiveness")]
        [Tooltip("How quickly the character reaches its target speed on the ground (higher = snappier).")]
        [Min(0.1f)] public float GroundAcceleration = 12f;
        [Tooltip("Fraction of ground acceleration available while airborne.")]
        [Range(0f, 1f)] public float AirControl = 0.3f;
        [Tooltip("How quickly the character turns to face its movement direction (higher = snappier).")]
        [Min(0.1f)] public float TurnSharpness = 12f;

        [Header("Jumping & Gravity")]
        [Min(0f)] public float JumpHeight = 1.2f;
        [Tooltip("Gravity acceleration (negative).")]
        public float Gravity = -22f;
        [Tooltip("Small downward speed applied while grounded to keep the controller snapped to slopes.")]
        public float GroundedGravity = -3f;
        [Tooltip("Maximum fall speed (negative).")]
        public float TerminalVelocity = -50f;
        [Tooltip("Grace period after walking off a ledge during which a jump is still allowed.")]
        [Min(0f)] public float CoyoteTime = 0.12f;
        [Tooltip("A jump pressed this long before landing is still executed on landing.")]
        [Min(0f)] public float JumpBufferTime = 0.15f;

        [Header("Capsule")]
        [Min(0.5f)] public float StandingHeight = 1.8f;
        [Min(0.5f)] public float CrouchHeight = 1.1f;
        [Min(0.1f)] public float Radius = 0.35f;
        [Tooltip("Height change speed when crouching or standing up (m/s).")]
        [Min(0.1f)] public float CrouchTransitionSpeed = 6f;

        [Header("Stamina Costs")]
        [Min(0f)] public float SprintStaminaPerSecond = 18f;
        [Min(0f)] public float JumpStaminaCost = 10f;

        private void OnValidate()
        {
            SprintSpeed = Mathf.Max(SprintSpeed, WalkSpeed);
            CrouchHeight = Mathf.Min(CrouchHeight, StandingHeight);
            Radius = Mathf.Min(Radius, CrouchHeight * 0.5f);
            Gravity = Mathf.Min(Gravity, -0.1f);
            TerminalVelocity = Mathf.Min(TerminalVelocity, -1f);
        }
    }
}
