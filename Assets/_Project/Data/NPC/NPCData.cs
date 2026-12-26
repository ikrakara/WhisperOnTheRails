using UnityEngine;

namespace WhisperOnTheRails.Data
{
    // Stores tunable NPC movement, perception, state timing and combat values.
    [CreateAssetMenu(fileName = "NPCData", menuName = "WhisperOnTheRails/NPC Data")]
    public sealed class NPCData : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "NPC";
        [Tooltip("Picture sheets of the characters that use this data; the first one is the default.")]
        public NpcLook[] looks;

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
        [Tooltip("Speed of a fox that chases the player or runs to a loud noise. 0 = she always walks.")]
        [Min(0f)] public float runSpeed = 0f;
        [Min(0f)] public float attackRange = 1.2f;
        [Min(0f)] public float attackWindup = 0.35f;
        [Min(0)] public int damage = 10;
        [Min(0f)] public float attackCooldown = 2f;
        [Min(0f)] public float fleeHideTime = 3f;
        [Min(1)] public int chaseSearchRings = 3;
        [Tooltip("Hazel stands and looks around this long at each patrol waypoint.")]
        [Min(0f)] public float patrolLookTime = 1f;
        [Tooltip("How long the lunge is shown after the bite, before Hazel runs away.")]
        [Min(0f)] public float attackLungeTime = 0.3f;
        [Tooltip("After bringing a stolen letter home, Hazel leaves the player alone this long (a fair chance to get it back).")]
        [Min(0f)] public float theftCalmTime = 6f;
        [Tooltip("But while she is calm she still notices a player who walks this close to her. Sneaking is safe.")]
        [Min(0f)] public float calmSightRange = 2.6f;
        [Tooltip("When the player takes the letters out of her burrow, he has this long to get away.")]
        [Min(0f)] public float emptyBurrowTime = 1.5f;
        [Tooltip("Quieter steps than this count as sneaking (noise radius: sneak 1.5, walk 3).")]
        [Min(0f)] public float calmSneakSpeed = 2f;
        [Tooltip("The bite lands if the player is this close when the crouch ends (she lunges forward).")]
        [Min(0f)] public float biteReach = 2f;

        [Tooltip("After a bite that missed (he ran away in time) she stays on him and may bite again this soon.")]
        [Min(0f)] public float missedBiteRest = 1.5f;

        [Header("Noise (contract-v4)")]
        [Tooltip("A noise that reaches this far (run 6, landing 4.2, bush 4.2) is loud: it wakes Hazel even while she is content after a theft. A normal step (3, in snow 4.05) does not.")]
        [Min(0f)] public float loudNoiseRadius = 4.15f;
        [Tooltip("Loud noises she heard while running home: she goes back there if they are not older than this.")]
        [Min(0f)] public float loudNoiseMemory = 4f;
        [Tooltip("Mino hides from a normal footstep only when it is closer than this.")]
        [Min(0f)] public float footstepScareDistance = 2f;
        [Tooltip("Mino approaches the station only if it heard a whisper this recently.")]
        [Min(0f)] public float whisperLureTime = 3f;
        [Tooltip("Hazel looks around this long at the place of a noise before patrolling again.")]
        [Min(0f)] public float investigateLookTime = 1.5f;
        [Min(0f), Tooltip("Seconds she looks around at the place where she lost the player")] public float searchLookTime = 2.5f;
        [Tooltip("Hazel ignores a noise older than this when she gets back to patrol.")]
        [Min(0f)] public float noiseRequestLifetime = 1.5f;
        [Tooltip("Longest time an acorn can keep Hazel busy; the lure ends earlier when she has finished looking.")]
        [Min(0f)] public float acornFocusTime = 10f;
        [Tooltip("Hazel sniffs around this long at an acorn.")]
        [Min(0f)] public float acornLookTime = 3f;
        [Tooltip("While an acorn has her attention, Hazel notices the player only this close.")]
        [Min(0f)] public float luredSightRange = 2.5f;

        [Header("Scent (Hazel)")]
        [Tooltip("So long after the last meeting she walks to where the player was a moment ago. 0 = never.")]
        [Min(0f)] public float scentPause = 0f;
        [Tooltip("She smells him only this close.")]
        [Min(0f)] public float scentRange = 24f;

        [Header("Guard")]
        [Tooltip("Full angle of the light cone the guard sees in. His lantern shows exactly this cone.")]
        [Range(10f, 180f)] public float lanternAngle = 68f;

        [Header("Owl")]
        [Tooltip("How long the owl stays awake and looks around after a noise.")]
        [Min(0f)] public float owlAwakeTime = 4f;
        [Tooltip("Radius of the alarm screech; it is a noise event at the player's position.")]
        [Min(0f)] public float owlAlarmRadius = 10f;
        [Tooltip("How long the owl stays in alarm before it can calm down.")]
        [Min(0f)] public float owlAlarmTime = 2f;

        // Mino and Mother Owl share their numbers but not their looks: the sprite in the scene tells who it is.
        public NpcLook FindLook(Sprite inScene)
        {
            if (looks == null || looks.Length == 0)
                return null;
            foreach (NpcLook look in looks)
                if (look != null && look.Portrait == inScene)
                    return look;
            return looks[0];
        }
    }
}
