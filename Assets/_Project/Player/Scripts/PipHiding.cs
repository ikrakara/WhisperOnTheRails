using UnityEngine;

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
        // While he is helpless (in the water, in a pit, cleaning his paws) the hunters lose sight of him too.
        public bool IsHidden => BehindLeaves || motor.Locked;

        private void Awake() => motor = GetComponent<PipMotor>();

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
