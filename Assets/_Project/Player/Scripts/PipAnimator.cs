using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Sends Pip's state to the Animator, flips the sprite to the facing side
    // and adds squash and stretch on dash and bump.
    // On ice his paws stop and he leans forward: he glides.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipAnimator : MonoBehaviour
    {
        private static readonly int StateParam = Animator.StringToHash("State");

        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private float squashAmount = 0.18f;
        [SerializeField] private float squashRecovery = 6f;
        [SerializeField, Tooltip("Degrees Pip leans while he slides on ice")] private float slideLean = 12f;

        private PipMotor motor;
        private PipTerrain terrain;
        private float lean;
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
            motor.StateChanged += OnStateChanged;
            motor.Dashed += OnDashed;
            motor.Bumped += OnBumped;
            motor.Landed += OnLanded;
        }

        private void OnDisable()
        {
            motor.StateChanged -= OnStateChanged;
            motor.Dashed -= OnDashed;
            motor.Bumped -= OnBumped;
            motor.Landed -= OnLanded;
        }

        private void OnStateChanged(PipState state)
        {
            if (animator != null)
                animator.SetInteger(StateParam, (int)state);
        }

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
                animator.speed = sliding ? 0f : 1f;
            float targetLean = sliding ? (body.flipX ? slideLean : -slideLean) : 0f;
            lean = Mathf.MoveTowards(lean, targetLean, slideLean * 8f * Time.deltaTime);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, lean);

            squash = Vector2.MoveTowards(squash, Vector2.zero, squashRecovery * Time.deltaTime * squashAmount);
            body.transform.localScale = new Vector3(1f + squash.x, 1f + squash.y, 1f);
            float lift = Mathf.Sin(motor.HopProgress * Mathf.PI) * motor.Data.hopHeight;
            body.transform.localPosition = bodyBase + new Vector3(0f, lift, 0f);
        }
    }
}
