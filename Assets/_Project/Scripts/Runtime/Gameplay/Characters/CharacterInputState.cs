using UnityEngine;

namespace Arena.Gameplay.Characters
{
    /// <summary>
    /// Device-independent movement intent for one character for one frame.
    /// Produced by the player controller today and by AI brains / network input later.
    /// </summary>
    public struct CharacterInputState
    {
        /// <summary>Desired movement direction in world space. Magnitude 0..1 controls speed.</summary>
        public Vector3 MoveDirection;

        /// <summary>True while the character wants to sprint.</summary>
        public bool Sprint;

        /// <summary>True only on the frame a jump was requested.</summary>
        public bool JumpRequested;

        /// <summary>True while the character wants to be crouched.</summary>
        public bool Crouch;

        /// <summary>
        /// Optional world-space direction the body must face (first-person look, AI aiming).
        /// Zero means: turn smoothly towards the movement direction (third-person style).
        /// </summary>
        public Vector3 FacingDirection;
    }
}
