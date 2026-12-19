using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.UI
{
    // HUD: durability bar, time left and delivery counter. Reads the start values once in Start,
    // then updates only through events (no polling every frame). The bar flashes on damage and turns red when low.
    public class HudController : MonoBehaviour
    {
        [Header("Data (start values)")]
        [SerializeField] private LevelData level;
        [SerializeField] private TrainData trainData;

        [Header("Channels")]
        [SerializeField] private IntEventChannel onDurabilityChanged;
        [SerializeField] private IntEventChannel onDamaged;
        [SerializeField] private IntEventChannel onTimerTick;
        [SerializeField] private IntEventChannel onDeliveryCompleted;

        [Header("Widgets")]
        [SerializeField, Tooltip("Fill child of the durability bar; its width follows durability")]
        private RectTransform durabilityFill;
        [SerializeField] private Image durabilityFillImage;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private TMP_Text deliveryText;

        [Header("Look")]
        [SerializeField] private Color normalColor = new Color(0.56f, 0.70f, 0.60f);
        [SerializeField] private Color lowColor = new Color(0.64f, 0.34f, 0.23f);
        [SerializeField] private Color flashColor = Color.white;
        [SerializeField, Min(0)] private int lowThreshold = 30;
        [SerializeField, Min(0f)] private float flashDuration = 0.2f;

        private int maxDurability = 100;
        private int durability;
        private float flashLeft;

        private void OnEnable()
        {
            if (onDurabilityChanged != null) { onDurabilityChanged.Raised += SetDurability; }
            if (onDamaged != null) { onDamaged.Raised += Flash; }
            if (onTimerTick != null) { onTimerTick.Raised += SetTime; }
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised += SetDeliveries; }
        }

        private void OnDisable()
        {
            if (onDurabilityChanged != null) { onDurabilityChanged.Raised -= SetDurability; }
            if (onDamaged != null) { onDamaged.Raised -= Flash; }
            if (onTimerTick != null) { onTimerTick.Raised -= SetTime; }
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised -= SetDeliveries; }
        }

        private void Start()
        {
            // Events raised before this listener existed are not received, so the start values are read once here.
            maxDurability = trainData != null ? trainData.maxDurability : 100;
            SetDurability(maxDurability);
            SetTime(level != null ? Mathf.CeilToInt(level.timeLimit) : 0);
            SetDeliveries(0);
        }

        private void Update()
        {
            if (flashLeft <= 0f)
            {
                return;
            }

            flashLeft -= Time.unscaledDeltaTime;
            if (flashLeft <= 0f)
            {
                ApplyBarColor();
            }
        }

        private void SetDurability(int value)
        {
            durability = Mathf.Max(0, value);
            if (durabilityFill != null)
            {
                float ratio = maxDurability > 0 ? Mathf.Clamp01((float)durability / maxDurability) : 0f;
                durabilityFill.anchorMax = new Vector2(ratio, 1f);
            }
            ApplyBarColor();
        }

        private void Flash(int damage)
        {
            flashLeft = flashDuration;
            if (durabilityFillImage != null)
            {
                durabilityFillImage.color = flashColor;
            }
        }

        private void SetTime(int secondsLeft)
        {
            if (timeText == null)
            {
                return;
            }
            int seconds = Mathf.Max(0, secondsLeft);
            timeText.text = $"{seconds / 60}:{seconds % 60:00}";
        }

        private void SetDeliveries(int completed)
        {
            if (deliveryText != null)
            {
                int goal = level != null ? level.deliveryGoal : 0;
                deliveryText.text = $"{completed}/{goal}";
            }
        }

        private void ApplyBarColor()
        {
            if (durabilityFillImage != null && flashLeft <= 0f)
            {
                durabilityFillImage.color = durability < lowThreshold ? lowColor : normalColor;
            }
        }
    }
}
