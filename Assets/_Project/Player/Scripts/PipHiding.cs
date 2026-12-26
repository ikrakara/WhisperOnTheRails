using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Pip is hidden while inside at least one bush (and not running).
    // Enemy sight checks read IsHidden; noise is still heard.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipHiding : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.5f;

        private PipMotor motor;
        private int bushCount;

        public bool InBush => bushCount > 0;
        private bool BehindLeaves => InBush && motor.State != PipState.Run;
        // For a moment after he fell into a pit nobody notices him at all (LeafPit sets how long).
        public bool IsUnnoticed => Time.time < unnoticedUntil;
        // While he is helpless in the water or in a web the hunters lose sight of him too.
        // In a pit only the time above counts; after it they can see him as always.
        public bool IsHidden => BehindLeaves || IsUnnoticed || (motor.Locked && !inPit);

        private TrainRuntimeState state;
        private float unnoticedUntil = -1f;
        private bool inPit;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            state = GetComponent<TrainRuntimeState>();
        }

        public void FallIntoPit(float graceDuration)
        {
            inPit = true;
            unnoticedUntil = Time.time + graceDuration;
            if (state != null) // at once, so the thump of the fall is not heard either
            {
                state.SetHidden(IsHidden);
                state.SetUnnoticed(IsUnnoticed);
            }
        }

        public void LeavePit() => inPit = false;

        public void Enter() => bushCount++;
        public void Exit() => bushCount = Mathf.Max(0, bushCount - 1);

        private void LateUpdate()
        {
            if (body == null)
                return;
            Color color = body.color;
            color.a = BehindLeaves ? hiddenAlpha : 1f;
            body.color = color;
        }
    }
}
