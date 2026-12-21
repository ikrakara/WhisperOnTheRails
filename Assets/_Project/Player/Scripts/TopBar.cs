using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Top of the screen: one envelope per invitation and the train clock.
    // The little train runs toward the moon; when it gets there the mail train leaves.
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
        [SerializeField] private TMP_Text label;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip whistle;
        [SerializeField] private float warnSeconds = 30f;
        [SerializeField, Tooltip("Big message in the middle of the screen")] private TMP_Text banner;
        [SerializeField, Tooltip("The night gets darker as midnight comes")] private Light2D globalLight;
        [SerializeField] private float nightIntensity = 0.45f;

        private float dayIntensity = -1f;
        private bool saidMinute;
        private float bannerUntil;

        private int delivered;
        private int secondsLeft = -1;
        private bool warned;
        private float popUntil;
        private int popIndex = -1;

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
        }

        private void OnTick(int seconds) => secondsLeft = seconds;

        private void ShowBanner(string text)
        {
            if (audioSource != null && whistle != null)
                audioSource.PlayOneShot(whistle);
            if (banner == null)
                return;
            banner.text = text;
            bannerUntil = Time.unscaledTime + 3f;
        }

        private void Update()
        {
            float limit = game != null && game.Level != null ? game.Level.timeLimit : 180f;
            float left = secondsLeft < 0 ? limit : secondsLeft;
            float progress = 1f - Mathf.Clamp01(left / limit);

            if (track != null && trainIcon != null)
            {
                float w = track.rect.width;
                trainIcon.anchoredPosition = new Vector2(-w / 2f + w * progress, trainIcon.anchoredPosition.y);
            }

            for (int i = 0; i < envelopes.Length; i++)
            {
                float s = 1f;
                if (i == popIndex && Time.unscaledTime < popUntil)
                    s = 1f + 0.5f * Mathf.Sin((popUntil - Time.unscaledTime) / 0.5f * Mathf.PI);
                envelopes[i].rectTransform.localScale = Vector3.one * s;
            }

            bool allDone = game != null && game.AllDelivered;
            bool late = left <= warnSeconds;
            if (globalLight != null)
            {
                if (dayIntensity < 0f)
                    dayIntensity = globalLight.intensity;
                globalLight.intensity = Mathf.Lerp(dayIntensity, nightIntensity, progress);
            }

            if (!allDone && left <= 60f && !saidMinute && secondsLeft >= 0)
            {
                saidMinute = true;
                ShowBanner("1 minute left! The train leaves at midnight!");
            }
            if (late && !warned && secondsLeft >= 0)
            {
                warned = true;
                ShowBanner(allDone ? "Run to the train!" : "30 seconds! The train is leaving!");
            }
            if (banner != null)
            {
                bool on = Time.unscaledTime < bannerUntil;
                banner.gameObject.SetActive(on);
                if (on)
                    banner.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.05f);
            }

            if (label == null)
                return;
            int m = Mathf.FloorToInt(left / 60f);
            int sec = Mathf.FloorToInt(left % 60f);
            string time = m + ":" + sec.ToString("00");
            if (allDone)
                label.text = "Back to the train!  " + time;
            else if (late)
                label.text = "The train leaves soon!  " + time;
            else
                label.text = "Invitations " + delivered + "/" + envelopes.Length + "    Train leaves in " + time;
            label.color = late ? Color.Lerp(new Color(1f, 0.45f, 0.4f), Color.white, Mathf.PingPong(Time.unscaledTime * 2f, 1f))
                               : new Color(0.25f, 0.17f, 0.12f);
        }
    }
}
