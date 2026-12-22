using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // Noise meter like a volume icon: five bars that light up from small to tall
    // (green, green, yellow, orange, red) and one word under it.
    public sealed class EarMeter : MonoBehaviour
    {
        [SerializeField] private PipNoise noise;
        [SerializeField] private Image ear;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Image[] bars;
        [SerializeField] private Color[] barColors =
        {
            new Color(0.45f, 0.9f, 0.5f), new Color(0.55f, 0.95f, 0.45f), new Color(1f, 0.85f, 0.3f),
            new Color(1f, 0.6f, 0.25f), new Color(1f, 0.3f, 0.3f),
        };
        [SerializeField] private Color offColor = new Color(1f, 1f, 1f, 0.15f);
        [SerializeField] private float loudAbove = 0.6f;

        private float shown;
        private bool wasLoud;

        // Raised once each time the meter goes into LOUD.
        public static event System.Action WentLoud;

        private void Update()
        {
            if (noise == null || bars == null)
                return;
            shown = Mathf.MoveTowards(shown, noise.Loudness, Time.deltaTime * 3f);
            int lit = Mathf.Clamp(Mathf.CeilToInt(shown * bars.Length - 0.05f), 0, bars.Length);
            for (int i = 0; i < bars.Length; i++)
                bars[i].color = i < lit ? barColors[Mathf.Min(i, barColors.Length - 1)] : offColor;

            Color c = lit == 0 ? barColors[0] : barColors[Mathf.Min(lit - 1, barColors.Length - 1)];
            bool loud = shown >= loudAbove;
            if (loud && !wasLoud)
                WentLoud?.Invoke();
            wasLoud = loud;
            label.text = lit == 0 ? "Silent" : loud ? "LOUD! Hazel hears you" : "Quiet";
            label.color = c;
            if (ear != null)
            {
                ear.color = c;
                ear.rectTransform.localRotation = Quaternion.Euler(0f, 0f, loud ? Mathf.Sin(Time.time * 40f) * 6f : 0f);
            }
        }
    }
}
