using UnityEngine;

namespace WhisperOnTheRails.Data
{
    // Stores tunable NPC movement, perception, state timing and combat values.
    [CreateAssetMenu(fileName = "NPCData", menuName = "WhisperOnTheRails/NPC Data")]
    public sealed class NPCData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "NPC";

        [Header("Movement")]
        [Min(0f)] public float moveSpeed = 2f;
        [Min(0.01f)] public float arriveDistance = 0.3f;
        [Min(0.1f)] public float stuckTime = 1.5f;
        [Min(0.05f)] public float repathInterval = 0.5f;

        [Header("Detection")]
        [Min(0f)] public float sightRange = 5f;
        [Min(0f)] public float hideSpeedThreshold = 3f;
        [Min(0f)] public float alertForgetTime = 2f;
        [Min(0f)] public float quietTimeBeforeApproach = 2f;
        [Min(0f)] public float hideSilenceTime = 3f;
        [Min(0f)] public float approachGiveUpTime = 2f;
        [Min(0f)] public float loseSightTime = 3f;

        [Header("Enemy")]
        [Min(0f)] public float attackRange = 1.2f;
        [Min(0f)] public float attackWindup = 0.35f;
        [Min(0)] public int damage = 10;
        [Min(0f)] public float attackCooldown = 2f;
        [Min(0f)] public float fleeHideTime = 3f;
        [Min(1)] public int chaseSearchRings = 3;
    }
}
