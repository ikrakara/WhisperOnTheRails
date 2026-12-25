using UnityEngine;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Frame animation for NPC sprites (no Animator needed). The pictures come from the NPC's look sheet
    // (see NpcLook): it blinks when it stands, steps as fast as it really moves, hides, Hazel runs when
    // she hunts or flees, crouches before a bite and lunges on it, and the badger lifts his lamp.
    // BodyMotion adds the weight: breathing, bouncing steps and the start when it notices something.
    // The frame lists below are only used by an NPC without a look sheet.
    [DefaultExecutionOrder(10)] // after SpriteFacing, which picks the view in the same frame
    public sealed class SpriteFrameAnimator : MonoBehaviour
    {
        private const float BiteFps = 14f;
        private const float SlowestStep = 0.7f; // units per second: slower than this the paws keep this pace
        private const float FastestStep = 4f;
        private const float PuffPause = 0.8f; // seconds between two little clouds, so a hunt does not get messy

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
        private float poseStart; // when the special pose or the bite began
        private int pose;
        private string lastState;
        private bool hadLetter;
        private BodyMotion motion;
        private float nextPuff;
        private Vector2 feetPlace;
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
            motion = new BodyMotion(body.transform, look.FeetBelow, look.Bounce);
            feetPlace = (Vector2)body.transform.localPosition + Vector2.down * look.FeetBelow;
            if (facing != null)
                facing.SetTurn(look.HopsWhenTurning, look.Bounce);
            hadLetter = npc.HasLetter;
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
            if (look != null)
                Move();
        }

        private bool Walking => npc.Mover != null && npc.Mover.HasPath;

        private bool Hurries => look.CanRun && (npc.StateName == "EnemyChaseState" || npc.StateName == "EnemyFleeState");
        private bool Attacks => npc.StateName == "EnemyAttackState";
        private bool Suspects => npc.StateName == "GuardSuspectState";

        private Sprite PickFromLook()
        {
            NpcView view = facing != null ? facing.View : NpcView.Side;
            float time = Time.time + ownTime;
            bool run = Hurries;
            CountSteps(run ? look.runFps : look.walkFps);

            int now = npc.IsHiddenNow ? 1 : Attacks ? (npc.IsBitingNow ? 3 : 2) : Suspects ? 4 : npc.IsPlayingNow ? 5 : 0;
            if (now != pose)
            {
                poseStart = Time.time;
                if (now == 1 || pose == 1)
                    motion.Pop(); // curls up, or comes out again
            }
            pose = now;
            float inPose = Time.time - poseStart;

            if (pose == 3)
                return look.Bite(view, inPose * BiteFps);
            if (pose != 0)
                return look.Special(view, inPose * look.SpecialFps);
            if (!Walking)
                return look.Idle(view, time);
            return run ? look.Run(view, step) : look.Walk(view, step);
        }

        private void Move()
        {
            string state = npc.StateName;
            if (state != lastState && (state == "GuardSuspectState" || state == "GuardTrackState" ||
                state == "PenguinFollowState" || (state == "PenguinPlayState" && lastState != null) ||
                (state == "EnemyChaseState" && lastState != "EnemyAttackState")))
                motion.Start(); // it heard or saw him
            lastState = state;
            if (npc.HasLetter && !hadLetter)
                motion.Start(); // the invitation is here
            hadLetter = npc.HasLetter;

            NpcView view = facing != null ? facing.View : NpcView.Side;
            bool side = view == NpcView.Side;
            float forward = body.flipX ? -1f : 1f;
            bool run = Hurries;
            float phase = pose == 0 && Walking ? step / (run ? look.RunFrames : look.WalkFrames) : -1f;
            float lean = !side ? 0f : pose == 2 ? -4f : pose == 3 ? 3f : phase < 0f ? 0f : run ? 4f : 2f;
            float stretch = pose == 2 ? -0.05f : pose == 3 ? -0.06f : 0f; // crouches, then flies long and flat
            motion.Apply(facing != null ? facing.Width : 1f, phase < 0f ? -1f : Mathf.Repeat(phase, 1f), side, lean * forward, stretch,
                facing != null ? facing.Motion : null);
            if (facing != null && facing.Motion.JustLanded && Walking && Time.time >= nextPuff)
            {
                nextPuff = Time.time + PuffPause;
                TurnPuff.Spawn((Vector2)body.transform.parent.position + feetPlace, body);
            }
        }

        private void CountSteps(float framesPerUnit)
        {
            if (Time.deltaTime <= 0f)
                return;
            float now = (transform.position - lastPosition).magnitude / Time.deltaTime;
            lastPosition = transform.position;
            speed = Mathf.Lerp(speed, now, 8f * Time.deltaTime);
            step = Mathf.Repeat(step + Mathf.Clamp(speed, SlowestStep, FastestStep) * framesPerUnit * Time.deltaTime, 1600f);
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
