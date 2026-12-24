using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // When Pip takes damage (for example Hazel's bite), he is knocked back like a bump.
    // Not after a fall into the water: he has just climbed out and would land in it again.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipHurt : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDamaged;
        [SerializeField] private float knockbackSpeed = 6f;

        private PipMotor motor;
        private PipWater water;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            water = GetComponent<PipWater>();
        }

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
            if (water != null && water.IsFalling)
                return;
            Vector2 away = -motor.Facing;
            motor.Bump(away * knockbackSpeed, transform.position, motor.Data.hardHitSpeed);
        }
    }
}
