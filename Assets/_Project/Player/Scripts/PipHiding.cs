using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Pip is hidden while inside at least one bush (and not running or dashing).
    // Enemy sight checks read IsHidden; noise is still heard.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipHiding : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField, Range(0f, 1f)] private float hiddenAlpha = 0.5f;

        private PipMotor motor;
        private int bushCount;

        public bool IsHidden => bushCount > 0 && motor.State != PipState.Run && motor.State != PipState.Dash;

        private void Awake() => motor = GetComponent<PipMotor>();

        public void Enter() => bushCount++;
        public void Exit() => bushCount = Mathf.Max(0, bushCount - 1);

        private void LateUpdate()
        {
            if (body == null)
                return;
            Color color = body.color;
            color.a = IsHidden ? hiddenAlpha : 1f;
            body.color = color;
        }
    }
}
