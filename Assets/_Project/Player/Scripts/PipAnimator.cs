using UnityEngine;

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
        private static readonly int[] StepOrder = { 2, 1, 3, 1 }; // left paw, together, right paw, together
        private const int HopState = 7; // the Animator's hop, next to the PipState numbers

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private float squashAmount = 0.18f;
        [SerializeField] private float squashRecovery = 6f;
        [SerializeField, Tooltip("Degrees Pip leans while he slides on ice")] private float slideLean = 12f;
        [SerializeField, Tooltip("Seconds for a turn from one view to another")] private float turnTime = 0.16f;
        [SerializeField, Tooltip("Steps per second when he walks up or down")] private float verticalStepRate = 7f;

        private enum View { Side, Down, Up }

        private PipMotor motor;
        private PipTerrain terrain;
        private float lean;
        private int shownState = -1;
        private float freezeAfter;
        private float shiverUntil;
        private Vector2 squash; // x = stretch amount, recovers to zero
        private Vector3 bodyBase;
        private View view = View.Side;
        private float side = 1f;  // 1 = looks right, -1 = looks left
        private float width = 1f; // gets narrow and wide again while he turns
        private float stepClock;

        // How wide the sprite is drawn right now, with the side as its sign; the letters on his back follow it.
        public float Turn => (view == View.Side ? side : 1f) * Mathf.Max(0.2f, width);
        public bool FacesCamera => view == View.Down;
        public bool FacesAway => view == View.Up;

        // The picture for walking up or down, or null when he is seen from the side.
        public string VerticalFrame { get; private set; }

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            terrain = GetComponent<PipTerrain>();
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
            int state = hop ? HopState : (int)motor.State;
            if (state == shownState)
                return;
            shownState = state;
            freezeAfter = Time.time + 0.06f; // let the new picture appear before the ice stops his paws
            animator.SetInteger(StateParam, state);
        }

        // Trembles for a moment, for example with cold paws.
        public void Shiver(float seconds) => shiverUntil = Time.time + seconds;

        // A short crouch, for example when he scoops snow.
        public void Duck() => squash = new Vector2(squashAmount, -squashAmount);

        private void OnBumped(Vector2 point, float strength) => squash = new Vector2(-squashAmount, squashAmount);
        private void OnLanded() => squash = new Vector2(squashAmount, -squashAmount);

        // He keeps his view until he clearly walks another way, so diagonals do not flicker.
        private void TurnToFacing()
        {
            Vector2 f = motor.Facing;
            bool onlySide = motor.IsAirborne || motor.IsStunned || motor.State == PipState.Whisper;
            float edge = view == View.Side ? 1.3f : 0.8f;
            View wanted = !onlySide && Mathf.Abs(f.y) > Mathf.Abs(f.x) * edge ? (f.y < 0f ? View.Down : View.Up) : View.Side;
            float wantedSide = Mathf.Abs(f.x) > 0.05f ? Mathf.Sign(f.x) : side;

            bool closing = wanted != view || (wanted == View.Side && wantedSide != side);
            width = Mathf.MoveTowards(width, closing ? 0f : 1f, 2f / turnTime * Time.deltaTime);
            if (closing && width <= 0.05f)
            {
                view = wanted;
                side = wantedSide;
            }

            VerticalFrame = null;
            if (view == View.Side)
                return;
            bool walking = motor.Velocity.sqrMagnitude > 0.1f && (terrain == null || !terrain.IsSliding);
            float rate = verticalStepRate * Mathf.Clamp(motor.Velocity.magnitude / 3.2f, 0.6f, 1.7f);
            stepClock = walking ? stepClock + rate * Time.deltaTime : 0f;
            int step = walking ? StepOrder[Mathf.FloorToInt(stepClock) % StepOrder.Length] : 1;
            VerticalFrame = (view == View.Down ? "pip_down_" : "pip_up_") + step;
        }

        private void LateUpdate()
        {
            if (body == null)
                return;
            TurnToFacing();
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
            body.transform.localRotation = Quaternion.Euler(0f, 0f, lean);

            squash = Vector2.MoveTowards(squash, Vector2.zero, squashRecovery * Time.deltaTime * squashAmount);
            body.transform.localScale = new Vector3((1f + squash.x) * Mathf.Max(0.2f, width), 1f + squash.y, 1f);
            float shake = Time.time < shiverUntil ? Mathf.Sin(Time.time * 70f) * 0.04f : 0f;
            float lift = Mathf.Sin(motor.HopProgress * Mathf.PI) * motor.Data.hopHeight;
            body.transform.localPosition = bodyBase + new Vector3(shake, lift, 0f);
        }
    }
}
