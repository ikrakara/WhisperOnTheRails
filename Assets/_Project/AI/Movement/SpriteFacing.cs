using UnityEngine;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Turns the NPC the way it is walking or looking: right, left (mirrored), towards us or away from us.
    // TurnMotion says how the turn looks; the picture changes when it is narrow.
    // SpriteFrameAnimator shows the frames of the current View.
    public sealed class SpriteFacing : MonoBehaviour
    {
        private const float Smoothing = 5f;        // small zigzags on the grid path do not turn the NPC
        private const float EnterVertical = 1.7f;  // clearly more up or down than sideways
        private const float LeaveVertical = 0.6f;
        private const float QuarterTurnPause = 0.8f; // a slanted path does not make it turn at every step

        [SerializeField] private SpriteRenderer target;
        [SerializeField, Min(0f)] private float minStep = 0.002f;

        private NPCBase npc;
        private Vector3 lastPosition;
        private Vector2 direction = Vector2.right;
        private NpcView wantedView;
        private bool wantedFlip;
        private bool shownFlip;
        private bool hops;
        private float bounce = 1f;
        private float width = 1f;
        private float nextQuarterTurn;

        public NpcView View { get; private set; }
        public TurnMotion Motion { get; } = new TurnMotion();
        public float Width => width * Motion.Width; // narrow while it turns

        private void Reset()
        {
            target = GetComponentInChildren<SpriteRenderer>();
        }

        private void Awake()
        {
            npc = GetComponent<NPCBase>();
            lastPosition = transform.position;
            if (target == null)
                return;
            wantedFlip = shownFlip = target.flipX;
            direction = shownFlip ? Vector2.left : Vector2.right;
            width = target.transform.localScale.x;
        }

        // Light animals hop when they turn, heavy ones turn softly (see NpcLook).
        public void SetTurn(bool lightAnimal, float weight)
        {
            hops = lightAnimal;
            bounce = weight;
        }

        // For NPCs without a mover (the owl).
        public void Face(Vector2 where)
        {
            direction = where.normalized;
            Choose();
        }

        private void LateUpdate()
        {
            Vector2 step = transform.position - lastPosition;
            lastPosition = transform.position;
            if (target == null)
                return;

            Vector2 look = npc != null ? npc.LookDirection : Vector2.zero;
            if (look == Vector2.zero && step.magnitude > minStep)
                look = step;

            if (look != Vector2.zero)
            {
                direction = Vector2.Lerp(direction, look.normalized, Smoothing * Time.deltaTime);
                Choose();
            }
            else if (target.flipX != shownFlip) // someone turned the sprite: Hazel looks around at a waypoint
            {
                direction = target.flipX ? Vector2.left : Vector2.right;
                Choose();
            }

            Turn();
        }

        private void Choose()
        {
            float ratio = wantedView == NpcView.Side ? EnterVertical : LeaveVertical;
            if (Mathf.Abs(direction.y) > Mathf.Abs(direction.x) * ratio)
            {
                wantedView = direction.y > 0f ? NpcView.Back : NpcView.Front;
                wantedFlip = false;
            }
            else
            {
                wantedView = NpcView.Side;
                wantedFlip = direction.x < 0f;
            }
        }

        private void Turn()
        {
            bool turning = wantedView != View || wantedFlip != shownFlip;
            bool turnsBack = wantedView == View || (wantedView != NpcView.Side && View != NpcView.Side);
            if (!turnsBack && Motion.Width >= 1f && Time.time < nextQuarterTurn)
                turning = false; // turning right round never waits, or it would walk backwards
            if (Motion.Tick(turning, hops, bounce))
            {
                nextQuarterTurn = Time.time + QuarterTurnPause;
                View = wantedView;
                shownFlip = wantedFlip;
            }

            target.flipX = shownFlip;
            Vector3 scale = target.transform.localScale;
            scale.x = Width;
            target.transform.localScale = scale;
        }
    }
}
