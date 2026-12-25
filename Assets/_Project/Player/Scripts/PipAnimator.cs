using UnityEngine;
using WhisperOnTheRails.AI;

namespace WhisperOnTheRails.Player
{
    // Sends Pip's state to the Animator and turns him smoothly like a page between his four views:
    // right, left, towards the camera and away from it (PipOutfit has the pictures for the last two),
    // and adds squash and stretch on landing and bump.
    // In the air he shows the hop frames. On ice his paws stop and he leans forward: he glides.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipAnimator : MonoBehaviour
    {
        private static readonly int StateParam = Animator.StringToHash("State");
        private const int StepFrames = 16;
        private const int RunFrames = 10;
        private const int SneakFrames = 12;
        private const int AllSteps = 240; // every clip starts again here
        private const float FeetBelow = 0.6f; // from the middle of the picture to his paws
        private const int HopFrames = 6;
        private const float BreathTime = 2.2f; // seconds for one breath
        private const float BlinkEvery = 3.4f;
        private const float BlinkTime = 0.14f;
        public const float ShakePause = 0.5f; // from one shake to the next
        private const float ShakeTime = 0.36f;
        private const float PuffPause = 0.8f; // seconds between two little clouds under his paws
        private const int HopState = 7; // the Animator's hop, next to the PipState numbers

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private float squashAmount = 0.18f;
        [SerializeField] private float squashRecovery = 6f;
        [SerializeField, Tooltip("Degrees Pip leans while he slides on ice")] private float slideLean = 12f;
        [SerializeField, Tooltip("Walk frames per unit he moves, so his paws fit his speed")] private float walkFramesPerUnit = 10.5f;
        [SerializeField, Tooltip("The same for the run")] private float runFramesPerUnit = 5.6f;
        [SerializeField, Tooltip("The same for the sneak")] private float sneakFramesPerUnit = 10f;

        private enum View { Side, Down, Up }

        private PipMotor motor;
        private PipTerrain terrain;
        private float lean;
        private int shownState = -1;
        private float freezeAfter;
        private float shiverUntil;
        private float shakeFrom;
        private float shakeUntil;
        private Vector2 squash; // x = stretch amount, recovers to zero
        private Vector3 bodyBase;
        private View view = View.Side;
        private float side = 1f;  // 1 = looks right, -1 = looks left
        private readonly TurnMotion turning = new TurnMotion(); // narrow and wide again with a tiny hop
        private PipHiding hiding;
        private float nextPuff;
        private float stepClock;  // walk or run frame, grows with the way he goes
        private bool moving;
        private bool performs;    // a little scene moves him, not the player
        private Vector2 performedVelocity;

        private Vector2 Velocity => performs ? performedVelocity : motor.Velocity;
        private Vector2 Facing => performs ? performedVelocity : motor.Facing;
        private bool Runs => performs || motor.State == PipState.Run;

        // How wide the sprite is drawn right now, with the side as its sign; the letters on his back follow it.
        public float Turn => (view == View.Side ? side : 1f) * turning.Width;
        public SpriteRenderer Body => body;
        public bool FacesCamera => view == View.Down;
        public bool FacesAway => view == View.Up;

        // The Animator chose the clip (pip_walk_2 is the walk); this picks the frame that fits how far he went.
        // Walking towards or away from the camera has clips of its own.
        public string PickFrame(string animatorFrame)
        {
            string[] parts = animatorFrame.Split('_');
            string clip = parts.Length > 1 ? parts[1] : "";
            if (IsShaking && view == View.Side)
                return ShakePower > 0f ? "pip_idle_5" : "pip_idle_1"; // eyes closed
            if (view != View.Side)
                return "pip_" + (view == View.Down ? "down" : "up") + (moving ? "_" + Step(StepFrames) : "idle_" + Breath());
            switch (clip)
            {
                case "idle": return "pip_idle_" + Breath();
                case "walk": return "pip_walk_" + Step(StepFrames);
                case "run": return "pip_run_" + Step(RunFrames);
                case "sneak": return "pip_sneak_" + Step(SneakFrames);
                case "hop":
                    float progress = motor.IsAirborne ? motor.HopProgress : 1f;
                    return "pip_hop_" + (Mathf.Min((int)(progress * HopFrames), HopFrames - 1) + 1);
                default: return animatorFrame; // hit, whisper and dash
            }
        }

        private int Step(int count) => (int)stepClock % count + 1;

        // 1 to 4 = breathing in, 5 = blink.
        private static int Breath()
        {
            if (Mathf.Repeat(Time.time, BlinkEvery) < BlinkTime)
                return 5;
            return Mathf.RoundToInt(1.5f - 1.5f * Mathf.Cos(Time.time / BreathTime * 2f * Mathf.PI)) + 1;
        }

        // The paws move with the distance he really goes; on ice they stop.
        private void CountSteps()
        {
            bool sliding = terrain != null && terrain.IsSliding;
            float speed = Velocity.magnitude;
            moving = speed > 0.3f && !sliding;
            if (!moving)
                return;
            float perUnit = view != View.Side ? walkFramesPerUnit * Mathf.Lerp(1f, 0.75f, (speed - 3.2f) / 2.6f)
                : Runs ? runFramesPerUnit
                : motor.State == PipState.Sneak ? sneakFramesPerUnit : walkFramesPerUnit;
            stepClock = Mathf.Repeat(stepClock + speed * perUnit * Time.deltaTime, AllSteps);
        }

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            terrain = GetComponent<PipTerrain>();
            hiding = GetComponent<PipHiding>();
            if (body != null)
                bodyBase = body.transform.localPosition;
        }

        private void OnEnable()
        {
            motor.Bumped += OnBumped;
            motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            motor.Bumped -= OnBumped;
            motor.Landed -= OnLanded;
        }

        // Tells the Animator what Pip does; a hop looks the same from a walk or a run.
        private void ShowState()
        {
            bool hop = motor.IsAirborne && motor.State != PipState.Bump;
            int state = hop ? HopState : (int)(performs ? PipState.Run : motor.State);
            if (state == shownState)
                return;
            shownState = state;
            freezeAfter = Time.time + 0.06f; // let the new picture appear before the ice stops his paws
            animator.SetInteger(StateParam, state);
        }

        // For small scenes like getting off the train: he runs this way although nobody steers him.
        public void Perform(Vector2 velocity)
        {
            if (!performs) // he already looks the right way when he appears
                view = Mathf.Abs(velocity.y) > Mathf.Abs(velocity.x) ? (velocity.y > 0f ? View.Up : View.Down) : View.Side;
            performs = true;
            performedVelocity = velocity;
        }

        public void StopPerforming() => performs = false;

        // Trembles for a moment, for example with cold paws.
        public void Shiver(float seconds) => shiverUntil = Time.time + seconds;

        // Shakes something off like a wet dog, once every ShakePause.
        public void Shake(float seconds)
        {
            shakeFrom = Time.time;
            shakeUntil = Time.time + seconds;
        }

        private bool IsShaking => Time.time < shakeUntil;
        // 1 at the start of every shake, then it dies down to 0.
        private float ShakePower => IsShaking ? Mathf.Clamp01(1f - ShakePhase / ShakeTime) : 0f;
        private float ShakePhase => Mathf.Repeat(Time.time - shakeFrom, ShakePause);

        // A short crouch, for example when he scoops snow.
        public void Duck() => squash = new Vector2(squashAmount, -squashAmount);

        private void OnBumped(Vector2 point, float strength) => squash = new Vector2(-squashAmount, squashAmount);
        private void OnLanded() => squash = new Vector2(squashAmount, -squashAmount);

        // He keeps his view until he clearly walks another way, so diagonals do not flicker.
        private void TurnToFacing()
        {
            Vector2 f = Facing;
            bool onlySide = IsShaking || motor.IsAirborne || motor.IsStunned || motor.State == PipState.Whisper;
            float edge = view == View.Side ? 1.3f : 0.8f;
            View wanted = !onlySide && Mathf.Abs(f.y) > Mathf.Abs(f.x) * edge ? (f.y < 0f ? View.Down : View.Up) : View.Side;
            float wantedSide = Mathf.Abs(f.x) > 0.05f ? Mathf.Sign(f.x) : side;

            bool closing = wanted != view || (wanted == View.Side && wantedSide != side);
            bool quiet = motor.IsAirborne || motor.State == PipState.Sneak || (terrain != null && terrain.IsSliding);
            if (turning.Tick(closing, !quiet, 1f))
            {
                view = wanted;
                side = wantedSide;
            }
        }

        private void LateUpdate()
        {
            if (body == null)
                return;
            TurnToFacing();
            CountSteps();
            body.flipX = view == View.Side && side < 0f;

            bool sliding = terrain != null && terrain.IsSliding;
            if (animator != null)
            {
                ShowState();
                animator.speed = sliding && !motor.IsAirborne && Time.time > freezeAfter ? 0f : 1f;
            }
            float look = body.flipX ? -1f : 1f;
            float targetLean = sliding && view == View.Side ? -slideLean * look : 0f;
            lean = Mathf.MoveTowards(lean, targetLean, slideLean * 8f * Time.deltaTime);
            Weight(out float extra, out float tilt);
            float wag = ShakePhase * 2f * Mathf.PI * 6.5f;
            tilt += 13f * Mathf.Sin(wag) * ShakePower;
            extra -= 0.07f * Mathf.Sin(wag + 1f) * ShakePower;
            Quaternion turn = Quaternion.Euler(0f, 0f, lean + tilt * (view == View.Side ? look : 1f));
            body.transform.localRotation = turn;

            squash = Vector2.MoveTowards(squash, Vector2.zero, squashRecovery * Time.deltaTime * squashAmount);
            float tall = (1f + squash.y) * (1f + extra) * (1f + turning.Stretch);
            body.transform.localScale = new Vector3((1f + squash.x) / (1f + extra) / (1f + turning.Stretch) * turning.Width, tall, 1f);
            float shake = Time.time < shiverUntil ? Mathf.Sin(Time.time * 70f) * 0.04f : 0f;
            float lift = Mathf.Sin(motor.HopProgress * Mathf.PI) * motor.Data.hopHeight + turning.Lift;
            // He gets flat and leans around his paws, not around the middle of the picture.
            Vector3 toPaws = Vector3.down * FeetBelow;
            body.transform.localPosition = bodyBase + toPaws - turn * (toPaws * tall) + new Vector3(shake, lift, 0f);

            bool seen = hiding == null || !hiding.IsHidden;
            if (turning.JustLanded && moving && seen && !motor.IsAirborne && Time.time >= nextPuff)
            {
                nextPuff = Time.time + PuffPause;
                TurnPuff.Spawn(body.transform.parent.position + bodyBase + toPaws, body);
            }
        }

        // Weight: flat when a paw comes down, long between two steps and at the start of a hop, and he breathes.
        private void Weight(out float extra, out float tilt)
        {
            if (motor.IsAirborne)
            {
                float p = motor.HopProgress;
                extra = 0.13f * Mathf.Cos(p * Mathf.PI) * (p < 0.5f ? 1f : -0.6f);
                tilt = 7f * Mathf.Cos(p * Mathf.PI); // nose up, then nose down
                return;
            }
            if (!moving)
            {
                extra = 0.01f - 0.01f * Mathf.Cos(Time.time / BreathTime * 2f * Mathf.PI);
                tilt = 0f;
                return;
            }
            bool side = view == View.Side;
            int frames = side && Runs ? RunFrames : side && motor.State == PipState.Sneak ? SneakFrames : StepFrames;
            float phase = stepClock / frames * 2f * Mathf.PI;
            extra = 0.034f * Mathf.Sin(phase * 2f - 0.9f);
            tilt = side ? (Runs ? -4f : -2f) : 1.7f * Mathf.Sin(phase - 0.5f);
        }
    }
}
