using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // All tuning values for Pip in one asset, so they can be changed without touching code.
    [CreateAssetMenu(menuName = "Whisper on the Rails/Data/Pip Data", fileName = "PipData")]
    public sealed class PipData : ScriptableObject
    {
        [Header("Speed (units per second, 1 unit = 1 cell)")]
        public float sneakSpeed = 1.6f;
        public float walkSpeed = 3.2f;
        public float runSpeed = 5.8f;

        [Header("Acceleration")]
        [Tooltip("Seconds to reach run speed from standing still.")]
        public float accelerationTime = 0.22f;
        [Tooltip("Seconds to stop from run speed.")]
        public float decelerationTime = 0.12f;
        [Tooltip("Acceleration multiplier by current speed (x = speed / run speed). Low at the start = soft start.")]
        public AnimationCurve accelerationCurve = AnimationCurve.EaseInOut(0f, 0.35f, 1f, 1f);

        [Header("Dash")]
        public float dashSpeed = 11f;
        public float dashDuration = 0.14f;
        public float dashCooldown = 0.45f;
        [Tooltip("A dash pressed this long before it is allowed is remembered (input buffer).")]
        public float dashBufferTime = 0.15f;

        [Header("Hop (jump over water)")]
        public float hopDuration = 0.45f;
        public float hopHeight = 0.5f;
        public float hopCooldown = 0.1f;
        [Tooltip("A hop pressed this long before landing is remembered (jump buffering).")]
        public float hopBufferTime = 0.15f;
        [Tooltip("After stepping off solid ground, Pip can still hop for this long (coyote time).")]
        public float coyoteTime = 0.12f;

        [Header("Bump (hitting a tree or rock)")]
        [Tooltip("Hits slower than this only stop Pip; faster hits bounce him back.")]
        public float bumpMinSpeed = 4f;
        [Range(0f, 1f)] public float bumpBounce = 0.45f;
        public float bumpStunTime = 0.18f;

        [Header("Noise radius (units)")]
        public float sneakNoise = 1.5f;
        public float walkNoise = 3f;
        public float runNoise = 6f;
        public float dashNoise = 4.5f;
        public float whisperNoise = 2.5f;
        public float bushNoise = 2f;

        [Header("Step timing (seconds between footsteps)")]
        public float sneakStepInterval = 0.5f;
        public float walkStepInterval = 0.38f;
        public float runStepInterval = 0.26f;
        public float whisperInterval = 0.5f;

        [Header("Acorn")]
        public int startAcorns = 3;
        public float throwDistance = 6f;
        public float throwFlightTime = 0.55f;
        public float acornNoise = 5f;
    }
}
