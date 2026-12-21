using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Little sound waves next to Pip's head: none when silent, up to three when loud.
    // Green = safe, yellow = careful, red = Hazel can hear you.
    public sealed class SoundWaves : MonoBehaviour
    {
        [SerializeField] private PipNoise noise;
        [SerializeField] private SpriteRenderer[] waves;
        [SerializeField] private float[] thresholds = { 0.12f, 0.35f, 0.6f };

        private float shown;

        private void LateUpdate()
        {
            if (noise == null)
                return;
            shown = Mathf.MoveTowards(shown, noise.Loudness, Time.deltaTime * 2.5f);
            Color c = shown < thresholds[1] ? new Color(0.5f, 1f, 0.6f)
                    : shown < thresholds[2] ? new Color(1f, 0.85f, 0.3f)
                    : new Color(1f, 0.35f, 0.3f);
            for (int i = 0; i < waves.Length; i++)
            {
                bool on = shown >= thresholds[i];
                waves[i].enabled = on;
                if (!on)
                    continue;
                float pulse = 1f + Mathf.Sin(Time.time * 10f - i) * 0.08f;
                waves[i].transform.localScale = Vector3.one * pulse;
                waves[i].color = c;
            }
            // Face the waves away from the way Pip looks (sprite flips with x scale of the parent).
        }
    }
}
