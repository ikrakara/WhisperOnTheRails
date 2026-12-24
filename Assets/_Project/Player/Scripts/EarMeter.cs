using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // Noise card with a loudspeaker. The louder Pip is, the more sound waves light up
    // (green, yellow, orange, red); when it is loud enough for Hazel to come, the loudspeaker turns red and shakes.
    public sealed class EarMeter : MonoBehaviour
    {
        [SerializeField] private PipNoise noise;
        [SerializeField] private Image face;
        [SerializeField] private Sprite asleep;
        [SerializeField] private Sprite awake;
        [SerializeField, Tooltip("From the small wave to the big one")] private Image[] waves;
        [SerializeField] private Color[] waveColors =
        {
            new Color(0.59f, 0.84f, 0.43f), new Color(0.99f, 0.84f, 0.33f),
            new Color(0.97f, 0.59f, 0.24f), new Color(0.93f, 0.31f, 0.27f),
        };
        [SerializeField] private Color offColor = new Color(0.36f, 0.23f, 0.16f);
        [SerializeField] private float loudAbove = 0.6f;

        private float shown;
        private bool wasLoud;

        // Raised once each time the meter goes into loud.
        public static event System.Action WentLoud;

        private void Update()
        {
            if (noise == null || waves == null)
                return;
            shown = Mathf.MoveTowards(shown, noise.Loudness, Time.deltaTime * 3f);
            int lit = Mathf.Clamp(Mathf.CeilToInt(shown * waves.Length - 0.05f), 0, waves.Length);
            for (int i = 0; i < waves.Length; i++)
                waves[i].color = i < lit ? waveColors[Mathf.Min(i, waveColors.Length - 1)] : offColor;

            bool loud = shown >= loudAbove;
            if (loud != wasLoud)
            {
                if (face != null)
                    face.sprite = loud ? awake : asleep;
                if (loud)
                    WentLoud?.Invoke();
            }
            wasLoud = loud;
            if (face != null)
                face.rectTransform.localRotation = Quaternion.Euler(0f, 0f, loud ? Mathf.Sin(Time.time * 40f) * 5f : 0f);
        }
    }
}
