using UnityEngine;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Turns the NPC the way it is walking or looking: right, left (mirrored), towards us or away from us.
    // The sprite gets narrow and wide again like a turning page, and changes its picture when it is narrow.
    // SpriteFrameAnimator shows the frames of the current View.
    public sealed class SpriteFacing : MonoBehaviour
    {
        private const float Narrow = 0.25f;
        private const float Smoothing = 14f;       // small zigzags on the grid path do not turn the NPC
        private const float EnterVertical = 1.3f;  // clearly more up or down than sideways
        private const float LeaveVertical = 0.8f;

        [SerializeField] private SpriteRenderer target;
        [SerializeField, Min(0f)] private float minStep = 0.002f;
        [SerializeField, Min(0.01f)] private float turnTime = 0.18f;

        private NPCBase npc;
        private Vector3 lastPosition;
        private Vector2 direction = Vector2.right;
        private NpcView wantedView;
        private bool wantedFlip;
        private bool shownFlip;
        private float open = 1f; // 1 = full width
        private float width = 1f;

        public NpcView View { get; private set; }
        public float Width => width * open; // narrow while it turns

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
            open = Mathf.MoveTowards(open, turning ? Narrow : 1f, 2f / turnTime * Time.deltaTime);
            if (turning && open <= Narrow)
            {
                View = wantedView;
                shownFlip = wantedFlip;
            }

            target.flipX = shownFlip;
            Vector3 scale = target.transform.localScale;
            scale.x = width * open;
            target.transform.localScale = scale;
        }
    }
}
