using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.VFX
{
    // Plays a particle burst when a game event is raised (plan: hit, pickup sparkle, delivery confetti).
    // Sits on the Train prefab; the particle systems are its children and simulate in world space,
    // so a burst stays where it happened while the train drives on. Scaled time: bursts freeze on pause.
    [DisallowMultipleComponent]
    public class EventParticles : MonoBehaviour
    {
        [Header("Channels")]
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDamaged")]
        private IntEventChannel onDamaged;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnPickup")]
        private VoidEventChannel onPickup;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDeliveryCompleted")]
        private IntEventChannel onDeliveryCompleted;

        [Header("Particle systems (children)")]
        [SerializeField] private ParticleSystem hit;
        [SerializeField] private ParticleSystem pickupSparkle;
        [SerializeField] private ParticleSystem deliveryConfetti;

        private void OnEnable()
        {
            if (onDamaged != null) { onDamaged.Raised += PlayHit; }
            if (onPickup != null) { onPickup.Raised += PlayPickup; }
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised += PlayConfetti; }
        }

        private void OnDisable()
        {
            if (onDamaged != null) { onDamaged.Raised -= PlayHit; }
            if (onPickup != null) { onPickup.Raised -= PlayPickup; }
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised -= PlayConfetti; }
        }

        private void PlayHit(int amount) { Burst(hit); }
        private void PlayPickup() { Burst(pickupSparkle); }
        private void PlayConfetti(int completed) { Burst(deliveryConfetti); }

        private static void Burst(ParticleSystem system)
        {
            if (system != null)
            {
                system.Play();   // one burst at the current train position (emission is a single burst)
            }
        }
    }
}
