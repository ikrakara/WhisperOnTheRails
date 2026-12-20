using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.VFX
{
    // Screen shake (game feel): shakes the camera on damage and on emergency braking.
    // Smooth Perlin-noise offset around the camera's start position that fades out; strengths are tunable here.
    [DisallowMultipleComponent]
    public class CameraShake : MonoBehaviour
    {
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDamaged")]
        private IntEventChannel onDamaged;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnEmergencyBrake")]
        private VoidEventChannel onEmergencyBrake;

        [Header("Damage")]
        [SerializeField, Min(0f)] private float damageStrength = 0.35f;
        [SerializeField, Min(0.01f)] private float damageDuration = 0.3f;

        [Header("Emergency brake")]
        [SerializeField, Min(0f)] private float brakeStrength = 0.12f;
        [SerializeField, Min(0.01f)] private float brakeDuration = 0.18f;

        [SerializeField, Min(1f), Tooltip("How fast the shake moves")]
        private float frequency = 25f;

        private Vector3 basePosition;
        private float strength;
        private float duration = 1f;
        private float timeLeft;
        private float seed;

        private void Awake()
        {
            basePosition = transform.localPosition;
            seed = Random.value * 100f;
        }

        private void OnEnable()
        {
            if (onDamaged != null) { onDamaged.Raised += HandleDamaged; }
            if (onEmergencyBrake != null) { onEmergencyBrake.Raised += HandleEmergencyBrake; }
        }

        private void OnDisable()
        {
            if (onDamaged != null) { onDamaged.Raised -= HandleDamaged; }
            if (onEmergencyBrake != null) { onEmergencyBrake.Raised -= HandleEmergencyBrake; }
            transform.localPosition = basePosition;
            timeLeft = 0f;
        }

        private void HandleDamaged(int amount)
        {
            Shake(damageStrength, damageDuration);
        }

        private void HandleEmergencyBrake()
        {
            Shake(brakeStrength, brakeDuration);
        }

        // A weaker shake never cuts off a stronger one that is still running.
        private void Shake(float newStrength, float newDuration)
        {
            float currentStrength = timeLeft > 0f ? strength * (timeLeft / duration) : 0f;
            if (newStrength < currentStrength)
            {
                return;
            }
            strength = newStrength;
            duration = newDuration;
            timeLeft = newDuration;
        }

        private void LateUpdate()
        {
            if (timeLeft <= 0f)
            {
                return;
            }

            // Unscaled time: the shake still settles if the game pauses (for example Game Over) during it.
            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f)
            {
                transform.localPosition = basePosition;
                return;
            }

            float fade = timeLeft / duration;
            float t = Time.unscaledTime * frequency;
            Vector3 offset = new Vector3(
                Mathf.PerlinNoise(seed, t) * 2f - 1f,
                Mathf.PerlinNoise(seed + 10f, t) * 2f - 1f,
                0f);
            transform.localPosition = basePosition + offset * (strength * fade);
        }
    }
}
