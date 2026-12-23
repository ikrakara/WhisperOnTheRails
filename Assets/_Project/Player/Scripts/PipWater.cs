using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Water and stepping stones. Standing in water (no stone or bridge under Pip) makes him wade:
    // slow, and every step splashes loudly. Stepping stones are the quiet way across, but the gap
    // between them must be hopped; right after leaving a stone Pip may still hop for a moment
    // (coyote time, see CanTakeOff).
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipWater : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 1f)] private float wadeSpeed = 0.45f;
        [SerializeField] private float splashNoise = 5f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip splashClip;
        [SerializeField, Tooltip("Seconds between two splash sounds (the clip is longer than a step)")] private float splashSoundGap = 1f;
        [SerializeField] private ParticleSystem splash;

        private PipMotor motor;
        private PipNoise noise;
        private int waterCount;
        private int safeCount;
        private float lastGroundedTime;
        private float nextSplashSoundAt;

        public bool OverWater => waterCount > 0 && safeCount == 0;
        public bool IsWading => OverWater && !motor.IsAirborne && Time.time - lastGroundedTime > motor.Data.coyoteTime;
        public bool CanTakeOff => !OverWater || Time.time - lastGroundedTime <= motor.Data.coyoteTime;
        public float SpeedMultiplier => IsWading ? wadeSpeed : 1f;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            noise = GetComponent<PipNoise>();
        }

        private void OnEnable()
        {
            if (noise != null)
                noise.Stepped += OnStepped;
        }

        private void OnDisable()
        {
            if (noise != null)
                noise.Stepped -= OnStepped;
        }

        private void Update()
        {
            if (!motor.IsAirborne && !OverWater)
                lastGroundedTime = Time.time;
        }

        private void OnStepped(PipState state, GroundSurface surface)
        {
            if (!IsWading)
                return;
            noise.Emit(splashNoise, NoiseKind.Run);
            if (splash != null)
            {
                splash.transform.position = transform.position;
                splash.Emit(8);
            }
            if (audioSource != null && splashClip != null && Time.time >= nextSplashSoundAt)
            {
                nextSplashSoundAt = Time.time + splashSoundGap;
                audioSource.PlayOneShot(splashClip, 0.6f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<WaterZone>() != null) waterCount++;
            if (other.GetComponent<SafeGround>() != null) safeCount++;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<WaterZone>() != null) waterCount = Mathf.Max(0, waterCount - 1);
            if (other.GetComponent<SafeGround>() != null) safeCount = Mathf.Max(0, safeCount - 1);
        }
    }
}
