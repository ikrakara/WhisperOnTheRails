using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // Pip's health next to the heart: a pink bar that shrinks on OnDurabilityChanged
    // and flashes white on OnDamaged. Updated only by events.
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDurabilityChanged;
        [SerializeField] private IntEventChannel onDamaged;
        [SerializeField] private TrainData data;
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [SerializeField] private Color normalColor = new Color(1f, 0.38f, 0.48f);
        [SerializeField] private Color lowColor = new Color(0.85f, 0.15f, 0.22f);
        [SerializeField, Range(0f, 1f)] private float lowRatio = 0.3f;

        private int max = 100;
        private float flashUntil;
        private float ratio = 1f;

        private void OnEnable()
        {
            max = data != null ? Mathf.Max(1, data.maxDurability) : 100;
            if (onDurabilityChanged != null)
                onDurabilityChanged.Raised += OnChanged;
            if (onDamaged != null)
                onDamaged.Raised += OnDamaged;
            OnChanged(max);
        }

        private void OnDisable()
        {
            if (onDurabilityChanged != null)
                onDurabilityChanged.Raised -= OnChanged;
            if (onDamaged != null)
                onDamaged.Raised -= OnDamaged;
        }

        private void OnChanged(int value)
        {
            ratio = Mathf.Clamp01((float)value / max);
            if (fill != null)
                fill.anchorMax = new Vector2(ratio, 1f);
            if (fillImage != null && Time.unscaledTime >= flashUntil)
                fillImage.color = ratio <= lowRatio ? lowColor : normalColor;
        }

        private void OnDamaged(int amount)
        {
            flashUntil = Time.unscaledTime + 0.2f;
            if (fillImage != null)
                fillImage.color = Color.white;
        }

        private void Update()
        {
            if (flashUntil > 0f && Time.unscaledTime >= flashUntil)
            {
                flashUntil = 0f;
                OnChanged(Mathf.RoundToInt(ratio * max));
            }
        }
    }
}
