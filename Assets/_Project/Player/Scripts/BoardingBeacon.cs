using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A bouncing "Board the train here!" sign over the train door. Faint from the start so the
    // player knows where the trip ends, bright and bouncing once every invitation is delivered.
    public sealed class BoardingBeacon : MonoBehaviour
    {
        [SerializeField] private GameStateManager game;
        [SerializeField] private SpriteRenderer sign;
        [SerializeField] private UnityEngine.Rendering.Universal.Light2D glow;

        private Vector3 basePosition;

        private void Awake() => basePosition = transform.localPosition;

        private void Update()
        {
            bool ready = game != null && game.AllDelivered;
            float bounce = ready ? Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.35f : 0f;
            transform.localPosition = basePosition + Vector3.up * bounce;
            if (sign != null)
                sign.color = new Color(1f, 1f, 1f, ready ? 1f : 0.45f);
            if (glow != null)
                glow.intensity = ready ? 1.4f + Mathf.Sin(Time.time * 6f) * 0.3f : 0.4f;
        }
    }
}
