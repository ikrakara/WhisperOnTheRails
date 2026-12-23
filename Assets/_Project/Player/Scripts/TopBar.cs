using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Top of the screen: one envelope per invitation and the train clock.
    // Texts change only when an event arrives (OnTimerTick once a second, OnDeliveryCompleted);
    // Update only plays small animations (envelope pop, banner pulse, night fade).
    public sealed class TopBar : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private IntEventChannel onTimerTick;
        [SerializeField] private GameStateManager game;
        [SerializeField] private Image[] envelopes;
        [SerializeField] private Sprite emptyEnvelope;
        [SerializeField] private Sprite fullEnvelope;
        [SerializeField] private RectTransform track;
        [SerializeField] private RectTransform trainIcon;
        [SerializeField, Tooltip("Width of the station at the end of the track picture; the train stops before it")] private float stationSpace = 96f;
        [SerializeField] private TMP_Text label;
        [SerializeField, Tooltip("Big clock beside the track")] private TMP_Text timeText;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip whistle;
        [SerializeField] private float warnSeconds = 30f;
        [SerializeField, Tooltip("Big message in the middle of the screen")] private TMP_Text banner;
        [SerializeField, Tooltip("The card behind the banner text")] private GameObject bannerRoot;
        [SerializeField, Tooltip("The night gets darker as midnight comes")] private Light2D globalLight;
        [SerializeField] private float nightIntensity = 0.45f;
        [SerializeField, Tooltip("Color of the forest light at midnight")] private Color nightColor = new Color(0.55f, 0.62f, 1f);

        private static readonly Color Ink = new Color(0.25f, 0.17f, 0.12f);
        private static readonly Color Warn = new Color(0.85f, 0.15f, 0.15f);

        private int delivered;
        private float progress;
        private float dayIntensity = -1f;
        private Color dayColor;
        private bool saidMinute;
        private bool warned;
        private bool late;
        private float bannerUntil;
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
        }

        private void OnDelivered(int count)
        {
            delivered = Mathf.Clamp(count, 0, envelopes.Length);
            for (int i = 0; i < envelopes.Length; i++)
                envelopes[i].sprite = i < delivered ? fullEnvelope : emptyEnvelope;
            popIndex = delivered - 1;
            popUntil = Time.unscaledTime + 0.5f;
            RefreshLabel();
        }

        private void OnTick(int seconds)
        {
            float left = Mathf.Max(0, seconds);
            progress = 1f - Mathf.Clamp01(left / Limit);
            late = left <= warnSeconds;

            if (track != null && trainIcon != null)
            {
                // From the evening on the left to midnight on the right: the train stops in front of the station.
                float reach = (track.rect.width - trainIcon.rect.width) / 2f;
                trainIcon.anchoredPosition = new Vector2(Mathf.Lerp(-reach + 6f, reach - stationSpace, progress), trainIcon.anchoredPosition.y);
            }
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
                ShowBanner(AllDone ? "Run to the train!" : "30 seconds left!");
            }
            RefreshLabel();
        }

        private void RefreshLabel()
        {
            if (label == null)
                return;
            label.text = AllDone ? "Back to the train!" : "";
            label.color = late ? Warn : Ink;
        }

        private void ShowBanner(string text)
        {
            if (audioSource != null && whistle != null)
                audioSource.PlayOneShot(whistle);
            if (banner == null || bannerRoot == null)
                return;
            banner.text = text;
            bannerUntil = Time.unscaledTime + 3f;
            bannerRoot.SetActive(true);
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

            if (bannerRoot != null && bannerRoot.activeSelf)
            {
                if (Time.unscaledTime >= bannerUntil)
                    bannerRoot.SetActive(false);
                else
                    bannerRoot.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.05f);
            }

            if (late && timeText != null)
                timeText.transform.localScale = Vector3.one * (1f + Mathf.PingPong(Time.unscaledTime * 2f, 0.12f));
        }
    }
}
