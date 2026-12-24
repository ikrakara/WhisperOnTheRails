using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Shows where Pip gets back on the train. A wooden gate always stands at the door; once
    // every invitation is delivered a gold arrow bounces over it and small arrows run
    // through it, until the train leaves.
    public sealed class BoardingBeacon : MonoBehaviour
    {
        [SerializeField] private GameStateManager game;
        [SerializeField, Tooltip("The train door: the sign goes away when the train leaves")] private Transform door;
        [SerializeField] private SpriteRenderer sign;
        [SerializeField, Tooltip("L2: no boarding before the signal is lit (optional)")] private SignalLamp signal;
        [SerializeField] private UnityEngine.Rendering.Universal.Light2D glow;

        [SerializeField, Tooltip("Arrows on the platform, from the far one to the gate")] private SpriteRenderer[] arrows;
        [SerializeField] private float arrowSpeed = 2.2f;

        private Vector3 basePosition;

        private void Awake() => basePosition = transform.position;

        private void Update()
        {
            bool trainHere = door == null || Mathf.Abs(door.position.x - basePosition.x) < 0.3f;
            bool ready = trainHere && game != null && game.AllDelivered && (signal == null || signal.IsLit);
            float bounce = ready ? Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.35f : 0f;
            transform.position = basePosition + Vector3.up * bounce;
            if (sign != null)
                sign.enabled = ready;
            for (int i = 0; arrows != null && i < arrows.Length; i++)
            {
                // A light that runs over the arrows toward the train.
                float wave = Mathf.Repeat(Time.time * arrowSpeed - i, arrows.Length);
                arrows[i].enabled = ready;
                arrows[i].color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, 0.25f, Mathf.Min(1f, wave)));
            }
            if (glow != null)
                glow.intensity = ready ? 0.7f + Mathf.Sin(Time.time * 6f) * 0.15f : 0.25f;
        }
    }
}
