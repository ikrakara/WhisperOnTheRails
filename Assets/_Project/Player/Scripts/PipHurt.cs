using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // When Pip takes damage (for example Hazel's bite), he is knocked back like a bump.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipHurt : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDamaged;
        [SerializeField] private float knockbackSpeed = 6f;

        private PipMotor motor;

        private void Awake() => motor = GetComponent<PipMotor>();

        private void OnEnable()
        {
            if (onDamaged != null)
                onDamaged.Raised += OnDamaged;
        }

        private void OnDisable()
        {
            if (onDamaged != null)
                onDamaged.Raised -= OnDamaged;
        }

        private void OnDamaged(int amount)
        {
            Vector2 away = -motor.Facing;
            motor.Bump(away * knockbackSpeed, transform.position, motor.Data.hardHitSpeed);
        }
    }
}
