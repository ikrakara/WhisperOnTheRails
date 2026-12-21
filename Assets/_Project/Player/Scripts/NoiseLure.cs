using UnityEngine;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Lets an enemy hear thrown acorns: while it is patrolling, an acorn that lands within
    // the noise radius sends it to that spot. After arriving it goes on with its patrol.
    [RequireComponent(typeof(EnemyNPC))]
    public sealed class NoiseLure : MonoBehaviour
    {
        [SerializeField] private NoiseEventChannel onNoise;

        private EnemyNPC enemy;

        private void Awake() => enemy = GetComponent<EnemyNPC>();

        private void OnEnable()
        {
            if (onNoise != null)
                onNoise.Raised += OnNoise;
        }

        private void OnDisable()
        {
            if (onNoise != null)
                onNoise.Raised -= OnNoise;
        }

        private void OnNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.AcornLand || !noise.IsHeardAt(transform.position))
                return;
            if (enemy.StateName != "EnemyPatrolState")
                return;
            enemy.SetMoveTarget((Vector3)noise.Position);
        }
    }
}
