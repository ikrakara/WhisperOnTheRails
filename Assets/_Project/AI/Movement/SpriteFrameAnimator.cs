using UnityEngine;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Frame animation for NPC sprites (no Animator needed). The pictures come from the NPC's look sheet
    // (see NpcLook): it breathes when it stands, walks in the direction it goes, hides, and Hazel
    // crouches (first special frame) and lunges on the bite (second one).
    // The frame lists below are only used by an NPC without a look sheet.
    [DefaultExecutionOrder(10)] // after SpriteFacing, which picks the view in the same frame
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        private const float BreathFps = 1.6f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private NPCBase npc;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite hideFrame;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField, Min(0.1f)] private float walkFps = 6f;

        private NpcLook look;
        private SpriteFacing facing;

        // Name of the sprite shown right now (read by the sandbox test).
        public string CurrentFrameName => body != null && body.sprite != null ? body.sprite.name : "";

        private void Awake()
        {
            if (npc == null)
                npc = GetComponent<NPCBase>();
            facing = GetComponent<SpriteFacing>();
            look = npc != null && body != null ? npc.FindLook(body.sprite) : null;
            if (look == null)
                return;
            body.color = Color.white; // the sheet has the right colours, no tint needed
            enabled = true;           // Mother Owl had no frames of her own before
        }

        private void LateUpdate()
        {
            if (body == null || npc == null)
                return;

            Sprite next = look != null ? PickFromLook() : Pick();
            if (next != null && body.sprite != next)
                body.sprite = next;
        }

        private bool Walking => npc.Mover != null && npc.Mover.HasPath;

        private Sprite PickFromLook()
        {
            NpcView view = facing != null ? facing.View : NpcView.Side;
            if (npc.IsHiddenNow)
                return look.Special(view, Frame(BreathFps));
            if (npc.StateName == "EnemyAttackState")
                return look.Special(view, npc.IsBitingNow ? 1 : 0);
            return Walking ? look.Walk(view, Frame(look.walkFps)) : look.Idle(view, Frame(BreathFps));
        }

        private Sprite Pick()
        {
            if (npc.IsHiddenNow && hideFrame != null)
                return hideFrame;

            if (attackFrames != null && attackFrames.Length > 0 && npc.StateName == "EnemyAttackState")
                return attackFrames[npc.IsBitingNow ? attackFrames.Length - 1 : 0];

            if (walkFrames == null || walkFrames.Length == 0)
                return null;

            return walkFrames[Walking ? Frame(walkFps) % walkFrames.Length : 0];
        }

        private static int Frame(float fps) => Mathf.FloorToInt(Time.time * fps);
    }
}
