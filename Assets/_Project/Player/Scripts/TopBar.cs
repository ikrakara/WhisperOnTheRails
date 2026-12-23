using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Top of the screen: one envelope per invitation, a sky wheel that turns from evening to
    // midnight and the time until the train leaves.
    // Texts change only when an event arrives (OnTimerTick once a second, OnDeliveryCompleted);
    // Update only plays small animations (envelope pop, turning sky, night fade).
    public sealed class TopBar : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private IntEventChannel onTimerTick;
        [SerializeField] private GameStateManager game;
        [SerializeField] private Image[] envelopes;
        [SerializeField] private Sprite emptyEnvelope;
        [SerializeField] private Sprite fullEnvelope;
        [SerializeField, Tooltip("Sun on one half, moon on the other; turns half a circle until midnight")] private RectTransform skyWheel;
        [SerializeField, Tooltip("Small sign under the bar: back to the train")] private GameObject trainSign;
        [SerializeField] private TMP_Text trainSignText;
        [SerializeField, Tooltip("L2: the lamp that must be lit before the train leaves (optional)")] private SignalLamp signal;
        [SerializeField] private TMP_Text timeText;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip whistle;
        [SerializeField] private float warnSeconds = 30f;
        [SerializeField, Tooltip("Shows the last minute and the last 30 seconds")] private HudBanner banner;
        [SerializeField] private Sprite clockPicture;
        [SerializeField, Tooltip("The night gets darker as midnight comes")] private Light2D globalLight;
        [SerializeField] private float nightIntensity = 0.45f;
        [SerializeField, Tooltip("Color of the forest light at midnight")] private Color nightColor = new Color(0.55f, 0.62f, 1f);

        private static readonly Color Ink = new Color(1f, 0.94f, 0.8f);
        private static readonly Color Warn = new Color(1f, 0.55f, 0.42f);

        private int delivered;
        private float progress;
        private float dayIntensity = -1f;
        private Color dayColor;
        private bool saidMinute;
        private bool warned;
        private bool late;
        private float popUntil;
        private int popIndex = -1;

        private float Limit => game != null && game.Level != null ? game.Level.timeLimit : 180f;
        private bool AllDone => game != null && game.AllDelivered;

        private void OnEnable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised += OnDelivered;
            if (onTimerTick != null)
                onTimerTick.Raised += OnTick;
            if (signal != null)
                signal.Changed += RefreshSign;
            if (envelopes != null)
                foreach (Image e in envelopes)
                    if (e != null)
                        e.sprite = emptyEnvelope;
            OnTick(Mathf.RoundToInt(Limit));
        }

        private void OnDisable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised -= OnDelivered;
            if (onTimerTick != null)
                onTimerTick.Raised -= OnTick;
            if (signal != null)
                signal.Changed -= RefreshSign;
        }

        private void OnDelivered(int count)
        {
            delivered = Mathf.Clamp(count, 0, envelopes.Length);
            for (int i = 0; i < envelopes.Length; i++)
                envelopes[i].sprite = i < delivered ? fullEnvelope : emptyEnvelope;
            popIndex = delivered - 1;
            popUntil = Time.unscaledTime + 0.5f;
            RefreshSign();
        }

        private void OnTick(int seconds)
        {
            float left = Mathf.Max(0, seconds);
            progress = 1f - Mathf.Clamp01(left / Limit);
            late = left <= warnSeconds;

            if (timeText != null)
            {
                timeText.text = Mathf.FloorToInt(left / 60f) + ":" + Mathf.FloorToInt(left % 60f).ToString("00");
                timeText.color = late ? Warn : Ink;
            }
            if (!AllDone && left <= 60f && !saidMinute && seconds < Limit)
            {
                saidMinute = true;
                ShowBanner("1 minute left!");
            }
            if (late && !warned)
            {
                warned = true;
                ShowBanner(AllDone && (signal == null || signal.IsLit) ? "Run to the train!" : "30 seconds left!");
            }
            RefreshSign();
        }

        private void RefreshSign()
        {
            if (trainSign != null && trainSign.activeSelf != AllDone)
                trainSign.SetActive(AllDone);
            if (trainSignText != null)
                trainSignText.text = signal == null || signal.IsLit ? "Back to the train!" : "Light the signal lamp!";
        }

        private void ShowBanner(string text)
        {
            if (audioSource != null && whistle != null)
                audioSource.PlayOneShot(whistle);
            if (banner != null)
                banner.Show(clockPicture, text);
        }

        // Animations only, no text updates here.
        private void Update()
        {
            for (int i = 0; i < envelopes.Length; i++)
            {
                float s = 1f;
                if (i == popIndex && Time.unscaledTime < popUntil)
                    s = 1f + 0.5f * Mathf.Sin((popUntil - Time.unscaledTime) / 0.5f * Mathf.PI);
                envelopes[i].rectTransform.localScale = Vector3.one * s;
            }

            if (globalLight != null)
            {
                if (dayIntensity < 0f)
                {
                    dayIntensity = globalLight.intensity;
                    dayColor = globalLight.color;
                }
                float target = Mathf.Lerp(dayIntensity, nightIntensity, progress);
                globalLight.intensity = Mathf.MoveTowards(globalLight.intensity, target, Time.deltaTime * 0.05f);
                globalLight.color = Color.Lerp(dayColor, nightColor, progress);
            }

            if (skyWheel != null)
            {
                Quaternion turned = Quaternion.Euler(0f, 0f, -180f * progress);
                skyWheel.localRotation = Quaternion.RotateTowards(skyWheel.localRotation, turned, 40f * Time.deltaTime);
            }

            if (late && timeText != null)
                timeText.transform.localScale = Vector3.one * (1f + Mathf.PingPong(Time.unscaledTime * 2f, 0.12f));
        }
    }
}
