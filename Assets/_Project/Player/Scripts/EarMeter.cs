using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // Shows how loud Pip is as an ear: green and calm when quiet,
    // red and shaking when Hazel can hear him.
    public sealed class EarMeter : MonoBehaviour
    {
        [SerializeField] private PipNoise noise;
        [SerializeField] private Image ear;
        [SerializeField] private TMP_Text label;
        [SerializeField] private float quietBelow = 0.2f;
        [SerializeField] private float loudAbove = 0.55f;

        private float shown;

        private void Update()
        {
            if (noise == null)
                return;
            shown = Mathf.MoveTowards(shown, noise.Loudness, Time.deltaTime * 3f);

            Color c;
            string text;
            if (shown < quietBelow)
            {
                c = new Color(0.55f, 0.9f, 0.6f);
                text = "Silent";
            }
            else if (shown < loudAbove)
            {
                c = new Color(1f, 0.85f, 0.4f);
                text = "Quiet";
            }
            else
            {
                c = new Color(1f, 0.4f, 0.35f);
                text = "LOUD! Hazel hears you";
            }

            ear.color = c;
            label.text = text;
            label.color = c;
            float shake = shown >= loudAbove ? Mathf.Sin(Time.time * 40f) * 4f : 0f;
            ear.rectTransform.localRotation = Quaternion.Euler(0f, 0f, shake);
            ear.rectTransform.localScale = Vector3.one * (1f + shown * 0.3f);
        }
    }
}
