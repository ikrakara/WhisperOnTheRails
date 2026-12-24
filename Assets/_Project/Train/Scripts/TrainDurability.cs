using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Train
{
    // The train's health (IDamageable). Ignores damage while airborne or invulnerable, then gives a short
    // invulnerability window with a blinking sprite. Changes are published through events, not polled.
    [RequireComponent(typeof(TrainRuntimeState))]
    [DisallowMultipleComponent]
    public class TrainDurability : MonoBehaviour, IDamageable
    {
        private const float BlinkInterval = 0.1f;

        [SerializeField] private TrainData data;
        [SerializeField, Tooltip("Sprite that blinks during invulnerability (TrainVisual)")]
        private SpriteRenderer blinkRenderer;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDamaged")]
        private IntEventChannel onDamaged;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDurabilityChanged")]
        private IntEventChannel onDurabilityChanged;

        private TrainRuntimeState state;
        private int current;
        private float invulnerableLeft;
        private float blinkTimer;

        public int Current => current;
        public int Max => data != null ? data.maxDurability : 0;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
            if (data == null)
            {
                Debug.LogError($"[TrainDurability] '{name}' has no TrainData assigned.", this);
            }
            current = Max;
        }

        private void OnDisable()
        {
            EndInvulnerability();
        }

        private void Update()
        {
            if (invulnerableLeft <= 0f)
            {
                return;
            }

            invulnerableLeft -= Time.deltaTime;
            blinkTimer += Time.deltaTime;
            if (blinkTimer >= BlinkInterval && blinkRenderer != null)
            {
                blinkTimer = 0f;
                blinkRenderer.enabled = !blinkRenderer.enabled;
            }

            if (invulnerableLeft <= 0f)
            {
                EndInvulnerability();
            }
        }

        public void TakeDamage(int amount)
        {
            // Second safety check; attackers also check these flags before calling.
            if (amount <= 0 || current <= 0 || state.IsAirborne || state.IsInvulnerable)
            {
                return;
            }

            current = Mathf.Max(0, current - amount);
            if (onDamaged != null)
            {
                onDamaged.Raise(amount);
            }
            if (onDurabilityChanged != null)
            {
                onDurabilityChanged.Raise(current);
            }

            if (current > 0 && data != null && data.invulnerabilityDuration > 0f)
            {
                invulnerableLeft = data.invulnerabilityDuration;
                blinkTimer = 0f;
                state.SetInvulnerable(true);
            }
        }

        // A strawberry or a potion. Returns false when nothing is missing.
        public bool Heal(int amount)
        {
            if (amount <= 0 || current <= 0 || current >= Max)
            {
                return false;
            }

            current = Mathf.Min(Max, current + amount);
            if (onDurabilityChanged != null)
            {
                onDurabilityChanged.Raise(current);
            }
            return true;
        }

        private void EndInvulnerability()
        {
            invulnerableLeft = 0f;
            if (state != null)
            {
                state.SetInvulnerable(false);
            }
            if (blinkRenderer != null)
            {
                blinkRenderer.enabled = true;
            }
        }
    }
}
