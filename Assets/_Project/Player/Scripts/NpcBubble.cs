using UnityEngine;
using WhisperOnTheRails.AI;

namespace WhisperOnTheRails.Player
{
    // Shows what an NPC is thinking above its head, so the player can read the AI:
    // Mino waiting for mail = letter, alarmed or hiding = question mark, coming over = heart;
    // Hazel or the guard chasing = red exclamation mark, the guard having doubts, searching or reading footprints =
    // question mark, the penguin following Pip or playing = heart.
    public sealed class NpcBubble : MonoBehaviour
    {
        [SerializeField] private NPCBase npc;
        [SerializeField] private SpriteRenderer bubble;
        [SerializeField] private Sprite letter;
        [SerializeField] private Sprite question;
        [SerializeField] private Sprite heart;
        [SerializeField] private Sprite alert;
        [SerializeField] private float height = 1.2f;

        private void LateUpdate()
        {
            if (npc == null || bubble == null)
                return;
            Sprite sprite = Pick();
            bubble.enabled = sprite != null;
            if (sprite == null)
                return;
            bubble.sprite = sprite;
            bubble.transform.localPosition = new Vector3(0f, height + Mathf.Sin(Time.time * 4f) * 0.06f, 0f);
        }

        private Sprite Pick()
        {
            switch (npc.StateName)
            {
                case "EnemyChaseState":
                case "EnemyAttackState":
                case "GuardChaseState":
                    return alert;
                case "GuardSuspectState":
                case "GuardTrackState":
                case "GuardSearchState":
                case "ShyAlertState":
                case "ShyHideState":
                    return question;
                case "ShyApproachState":
                case "PenguinFollowState":
                case "PenguinPlayState":
                    return heart;
                case "ShyIdleState":
                    return npc is ShyNPC shy && !shy.IsDelivered ? letter : null;
                default:
                    return null;
            }
        }
    }
}
