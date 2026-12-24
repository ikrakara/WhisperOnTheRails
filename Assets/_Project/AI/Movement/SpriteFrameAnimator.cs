using UnityEngine;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Frame animation for NPC sprites (no Animator needed). The pictures come from the NPC's look sheet
    // (see NpcLook): it breathes and blinks when it stands, steps as fast as it really moves, hides,
    // and Hazel runs when she hunts or flees, crouches before a bite and lunges on it.
    // The frame lists below are only used by an NPC without a look sheet.
    [DefaultExecutionOrder(10)] // after SpriteFacing, which picks the view in the same frame
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        private const float SpecialFps = 9f;
        private const float BiteFps = 14f;
        private const float SlowestStep = 0.7f; // units per second: slower than this the paws keep this pace
        private const float FastestStep = 4f;

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private NPCBase npc;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite hideFrame;
        [SerializeField] private Sprite[] attackFrames;
        [SerializeField, Min(0.1f)] private float walkFps = 6f;

        private NpcLook look;
        private SpriteFacing facing;
        private Vector3 lastPosition;
        private float speed;     // how fast it really moves, smoothed
        private float step;      // walk or run frame, grows with the speed
        private float biteStart;
        private bool biting;
        private float ownTime;   // so that two NPCs do not blink together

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
            lastPosition = transform.position;
            ownTime = Mathf.Abs(transform.position.x * 1.7f + transform.position.y);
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

        private bool Hurries => look.CanRun && (npc.StateName == "EnemyChaseState" || npc.StateName == "EnemyFleeState");

        private Sprite PickFromLook()
        {
            NpcView view = facing != null ? facing.View : NpcView.Side;
            float time = Time.time + ownTime;
            bool bite = npc.StateName == "EnemyAttackState" && npc.IsBitingNow;
            if (bite && !biting)
                biteStart = Time.time;
            biting = bite;
            bool run = Hurries;
            CountSteps(run ? look.runFps : look.walkFps);

            if (npc.IsHiddenNow)
                return look.Special(view, time * 2f);
            if (bite)
                return look.Bite(view, (Time.time - biteStart) * BiteFps);
            if (npc.StateName == "EnemyAttackState")
                return look.Special(view, time * SpecialFps);
            if (!Walking)
                return look.Idle(view, time);
            return run ? look.Run(view, step) : look.Walk(view, step);
        }

        private void CountSteps(float framesPerUnit)
        {
            if (Time.deltaTime <= 0f)
                return;
            float now = (transform.position - lastPosition).magnitude / Time.deltaTime;
            lastPosition = transform.position;
            speed = Mathf.Lerp(speed, now, 8f * Time.deltaTime);
            step = Mathf.Repeat(step + Mathf.Clamp(speed, SlowestStep, FastestStep) * framesPerUnit * Time.deltaTime, 1200f);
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
