using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Sends Pip's state to the Animator, flips the sprite to the facing side
    // and adds squash and stretch on dash and bump.
    // In the air he shows the hop frames. On ice his paws stop and he leans forward: he glides.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipAnimator : MonoBehaviour
    {
        private static readonly int StateParam = Animator.StringToHash("State");
        private const int HopState = 7; // the Animator's hop, next to the PipState numbers

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private float squashAmount = 0.18f;
        [SerializeField] private float squashRecovery = 6f;
        [SerializeField, Tooltip("Degrees Pip leans while he slides on ice")] private float slideLean = 12f;

        private PipMotor motor;
        private PipTerrain terrain;
        private float lean;
        private int shownState = -1;
        private float freezeAfter;
        private float shiverUntil;
        private Vector2 squash; // x = stretch amount, recovers to zero
        private Vector3 bodyBase;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            terrain = GetComponent<PipTerrain>();
            if (body != null)
                bodyBase = body.transform.localPosition;
        }

        private void OnEnable()
        {
            motor.Dashed += OnDashed;
            motor.Bumped += OnBumped;
            motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            motor.Dashed -= OnDashed;
            motor.Bumped -= OnBumped;
            motor.Landed -= OnLanded;
        }

        // Tells the Animator what Pip does; a hop looks the same from a walk or a run.
        private void ShowState()
        {
            bool hop = motor.IsAirborne && motor.State != PipState.Dash && motor.State != PipState.Bump;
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

        private void OnDashed() => squash = new Vector2(squashAmount, -squashAmount);
        private void OnBumped(Vector2 point, float strength) => squash = new Vector2(-squashAmount, squashAmount);
        private void OnLanded() => squash = new Vector2(squashAmount, -squashAmount);

        private void LateUpdate()
        {
            if (body == null)
                return;
            if (Mathf.Abs(motor.Facing.x) > 0.05f)
                body.flipX = motor.Facing.x < 0f;

            bool sliding = terrain != null && terrain.IsSliding;
            if (animator != null)
            {
                ShowState();
                animator.speed = sliding && !motor.IsAirborne && Time.time > freezeAfter ? 0f : 1f;
            }
            float targetLean = sliding ? (body.flipX ? slideLean : -slideLean) : 0f;
            lean = Mathf.MoveTowards(lean, targetLean, slideLean * 8f * Time.deltaTime);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, lean);

            squash = Vector2.MoveTowards(squash, Vector2.zero, squashRecovery * Time.deltaTime * squashAmount);
            body.transform.localScale = new Vector3(1f + squash.x, 1f + squash.y, 1f);
            float shake = Time.time < shiverUntil ? Mathf.Sin(Time.time * 70f) * 0.04f : 0f;
            float lift = Mathf.Sin(motor.HopProgress * Mathf.PI) * motor.Data.hopHeight;
            body.transform.localPosition = bodyBase + new Vector3(shake, lift, 0f);
        }
    }
}
