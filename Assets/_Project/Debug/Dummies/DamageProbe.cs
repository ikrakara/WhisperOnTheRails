using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.DebugTools
{
    // Simulates Hazel's hit on a key press: checks IsAirborne / IsInvulnerable, then calls the train's IDamageable.
    // Sandbox_Ikranur only.
    public class DamageProbe : MonoBehaviour
    {
        [SerializeField] private TrainAnchor anchor;
        [SerializeField, Min(1)] private int damage = 10;
        [SerializeField] private Key damageKey = Key.K;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[damageKey].wasPressedThisFrame)
            {
                HitTrain();
            }
        }

        [ContextMenu("Hit Train Now")]
        public void HitTrain()
        {
            TrainRuntimeState train = anchor != null ? anchor.Train : null;
            if (train == null)
            {
                Debug.LogWarning("[DamageProbe] No train registered in TrainAnchor.", this);
                return;
            }

            if (train.IsAirborne || train.IsInvulnerable)
            {
                Debug.Log($"[DamageProbe] Hit ignored (airborne={train.IsAirborne}, invulnerable={train.IsInvulnerable}).", this);
                return;
            }

            IDamageable target = train.Damageable;
            if ((target as UnityEngine.Object) == null)
            {
                Debug.LogWarning($"[DamageProbe] Train '{train.name}' has no IDamageable component.", this);
                return;
            }

            target.TakeDamage(damage);
            Debug.Log($"[DamageProbe] Dealt {damage} damage to '{train.name}'.", this);
        }
    }
}
