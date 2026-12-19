using UnityEngine;

namespace WhisperOnTheRails.Train
{
    // Tunable train values (Data/Train/TrainData.asset). The noise multiplier exists only here.
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Data/Train Data", fileName = "TrainData")]
    public class TrainData : ScriptableObject
    {
        [Header("Speed")]
        [Min(0f)] public float maxSpeed = 6f;
        [Min(0.01f), Tooltip("Seconds from 0 to max speed")] public float timeToMaxSpeed = 2.5f;
        [Tooltip("x: normalized time 0-1, y: normalized speed 0-1")]
        public AnimationCurve accelerationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [Min(0f), Tooltip("Units/s^2")] public float brakeDeceleration = 3f;
        [Min(0f), Tooltip("Units/s^2")] public float emergencyBrakeDeceleration = 12f;
        [Min(0f)] public float emergencyBrakeCooldown = 1.5f;

        [Header("Jump")]
        [Min(0.01f)] public float jumpDuration = 0.5f;
        [Min(0f), Tooltip("Visual height of TrainVisual at the top of the jump")] public float jumpHeight = 0.5f;
        [Tooltip("x: normalized jump time 0-1, y: normalized height 0-1")]
        public AnimationCurve jumpHeightCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.5f, 1f), new Keyframe(1f, 0f));
        [Min(0f)] public float jumpCooldown = 0.3f;
        [Min(0f)] public float jumpBufferTime = 0.15f;
        [Min(0f), Tooltip("How long the JUMP BUFFERED label stays on the overlay")] public float jumpBufferLabelTime = 0.3f;

        [Header("Junction")]
        [Min(0f)] public float junctionInputBuffer = 0.6f;
        [Min(0f)] public float junctionLateChoiceWindow = 0.15f;

        [Header("Durability")]
        [Min(1)] public int maxDurability = 100;
        [Min(0f)] public float invulnerabilityDuration = 1f;

        [Header("Noise and stop (read through TrainRuntimeState)")]
        [Min(0f)] public float noiseMultiplier = 0.8f;
        [Min(0f)] public float hornNoiseRadius = 6f;
        [Min(0f)] public float hornActiveTime = 0.5f;
        [Min(0f)] public float stopSpeedThreshold = 0.5f;
    }
}
