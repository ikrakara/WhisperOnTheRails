using TMPro;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Prototype HUD: noise meter and acorn count. Will move into the real HUD later.
    public sealed class ProtoHud : MonoBehaviour
    {
        [SerializeField] private PipNoise noise;
        [SerializeField] private AcornThrower acorns;
        [SerializeField] private RectTransform noiseFill;
        [SerializeField] private UnityEngine.UI.Image noiseFillImage;
        [SerializeField] private TMP_Text acornText;
        [SerializeField] private Color quietColor = new Color(0.55f, 0.86f, 0.67f);
        [SerializeField] private Color loudColor = new Color(1f, 0.43f, 0.35f);

        private void OnEnable()
        {
            if (acorns != null)
                acorns.CountChanged += OnAcornsChanged;
        }

        private void OnDisable()
        {
            if (acorns != null)
                acorns.CountChanged -= OnAcornsChanged;
        }

        private void OnAcornsChanged(int count)
        {
            if (acornText != null)
                acornText.text = "Acorns " + count;
        }

        private void Update()
        {
            if (noise == null || noiseFill == null)
                return;
            float value = noise.Loudness;
            noiseFill.anchorMax = new Vector2(Mathf.Max(0.02f, value), 1f);
            if (noiseFillImage != null)
                noiseFillImage.color = Color.Lerp(quietColor, loudColor, value);
        }
    }
}
