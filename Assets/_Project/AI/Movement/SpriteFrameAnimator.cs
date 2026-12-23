using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Simple frame animation for NPC sprites (no Animator needed):
    // walking cycles walkFrames, standing shows the first walk frame,
    // hiding shows hideFrame, Hazel crouches (first attack frame) and lunges on the bite (last one).
    // walkFps sets the pace, so a slow turtle can use a low value.
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private NPCBase npc;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite hideFrame;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField, Min(0.1f)] private float walkFps = 6f;

        // Name of the sprite shown right now (read by the sandbox test).
        public string CurrentFrameName => body != null && body.sprite != null ? body.sprite.name : "";

        private void Awake()
        {
            if (npc == null)
                npc = GetComponent<NPCBase>();
        }

        private void LateUpdate()
        {
            if (body == null || npc == null)
                return;

            Sprite next = Pick();
            if (next != null && body.sprite != next)
                body.sprite = next;
        }

        private Sprite Pick()
        {
            if (npc.IsHiddenNow && hideFrame != null)
                return hideFrame;

            if (attackFrames != null && attackFrames.Length > 0 && npc.StateName == "EnemyAttackState")
                return attackFrames[npc.IsBitingNow ? attackFrames.Length - 1 : 0];

            if (walkFrames == null || walkFrames.Length == 0)
                return null;

            bool walking = npc.Mover != null && npc.Mover.HasPath;
            return walking ? Cycle(walkFrames, walkFps) : walkFrames[0];
        }

        private static Sprite Cycle(Sprite[] frames, float fps)
        {
            return frames[Mathf.FloorToInt(Time.time * fps) % frames.Length];
        }
    }
}
