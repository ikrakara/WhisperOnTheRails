using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Rail;

namespace WhisperOnTheRails.Interactables
{
    // Gate that opens and closes on a timer (IRailBlocker). While closed the train stops at its stop point
    // (done by TrainMovement, not by physics). Entering the stop zone fast while it is closed deals damage.
    [RequireComponent(typeof(Collider2D))]
    public class SwitchBarrier : MonoBehaviour, IRailBlocker
    {
        [SerializeField] private RailPath railPath;
        [SerializeField, Min(0f), Tooltip("How far in front of the gate the train stops (units along the path)")]
        private float stopOffset = 0.75f;
        [SerializeField, Min(0.1f)] private float closedTime = 2f;
        [SerializeField, Min(0.1f)] private float openTime = 3f;
        [SerializeField] private bool startClosed = true;
        [SerializeField, Min(0)] private int damage = 25;
        [SerializeField, Min(0f), Tooltip("Entering the stop zone faster than this while closed deals damage")]
        private float fastEntrySpeed = 1f;
        [SerializeField] private SpriteRenderer gateRenderer;
        [SerializeField] private Color closedColor = new Color(0.64f, 0.34f, 0.23f);
        [SerializeField] private Color openColor = new Color(0.56f, 0.70f, 0.60f, 0.35f);

        private bool closed;
        private float timer;
        private float stopDistance;

        public bool IsBlocking => closed;
        public float StopDistance => stopDistance;

        private void OnEnable()
        {
            if (railPath != null)
            {
                railPath.RegisterBlocker(this);
            }
        }

        private void OnDisable()
        {
            if (railPath != null)
            {
                railPath.UnregisterBlocker(this);
            }
        }

        private void Start()
        {
            if (railPath == null)
            {
                Debug.LogError($"[SwitchBarrier] '{name}' has no RailPath assigned.", this);
            }
            else
            {
                float gateDistance = railPath.GetClosestDistance(transform.position);
                stopDistance = railPath.Loop && railPath.Length > 0f
                    ? Mathf.Repeat(gateDistance - stopOffset, railPath.Length)
                    : Mathf.Max(0f, gateDistance - stopOffset);
            }

            closed = startClosed;
            timer = closed ? closedTime : openTime;
            UpdateVisual();
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f)
            {
                return;
            }

            closed = !closed;
            timer = closed ? closedTime : openTime;
            UpdateVisual();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!closed)
            {
                return;
            }

            TrainRuntimeState train = other.GetComponentInParent<TrainRuntimeState>();
            if (train == null || train.CurrentSpeed <= fastEntrySpeed)
            {
                return;
            }

            IDamageable target = train.Damageable;
            if (target != null)
            {
                target.TakeDamage(damage);
            }
        }

        private void UpdateVisual()
        {
            if (gateRenderer != null)
            {
                gateRenderer.color = closed ? closedColor : openColor;
            }
        }
    }
}
