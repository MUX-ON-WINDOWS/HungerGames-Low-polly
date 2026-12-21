using UnityEngine;

namespace Arena.Core.Utilities
{
    /// <summary>
    /// Critically-tunable damped spring for procedural animation (view-model sway, camera kicks).
    /// Stable at any frame rate thanks to semi-implicit Euler with a clamped time step.
    /// </summary>
    public struct SpringVector3
    {
        private const float MaxStep = 1f / 60f;

        public Vector3 Value;
        public Vector3 Velocity;

        /// <summary>Moves <see cref="Value"/> towards <paramref name="target"/>.</summary>
        /// <param name="stiffness">Pull strength towards the target (e.g. 120–300).</param>
        /// <param name="damping">Velocity damping (e.g. 12–25). Around 2*sqrt(stiffness) is critically damped.</param>
        public Vector3 Update(Vector3 target, float stiffness, float damping, float deltaTime)
        {
            // Sub-step large frames so low frame rates do not explode the spring.
            while (deltaTime > 0f)
            {
                float step = Mathf.Min(deltaTime, MaxStep);
                Vector3 acceleration = (target - Value) * stiffness - Velocity * damping;
                Velocity += acceleration * step;
                Value += Velocity * step;
                deltaTime -= step;
            }

            return Value;
        }

        /// <summary>Adds an instantaneous velocity kick (jumps, landings, recoil).</summary>
        public void AddImpulse(Vector3 impulse)
        {
            Velocity += impulse;
        }
    }
}
