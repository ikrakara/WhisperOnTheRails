using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // Pip's three hearts. A bite breaks one of them: the heart flashes, its two halves fall
    // off the sign and a cracked grey heart stays behind. The last heart beats as a warning.
    // The hearts change only when an event arrives.
    public sealed class HealthBar : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDurabilityChanged;
        [SerializeField] private TrainData data;
        [SerializeField, Tooltip("From left to right; the right one breaks first")] private Image[] hearts;
        [SerializeField] private Sprite whole;
        [SerializeField] private Sprite broken;
        [SerializeField, Tooltip("The two halves that fall down")] private RectTransform leftHalf;
        [SerializeField] private RectTransform rightHalf;
        [SerializeField] private float breakTime = 0.7f;

        private int max = 30;
        private int alive;
        private Coroutine breaking;

        private void OnEnable()
        {
            max = data != null ? Mathf.Max(1, data.maxDurability) : 30;
            if (onDurabilityChanged != null)
                onDurabilityChanged.Raised += OnChanged;
            HideHalves();
            alive = hearts.Length;
            Draw();
        }

        private void OnDisable()
        {
            if (onDurabilityChanged != null)
                onDurabilityChanged.Raised -= OnChanged;
            breaking = null;
        }

        private void OnChanged(int value)
        {
            int left = Mathf.CeilToInt(Mathf.Clamp01((float)value / max) * hearts.Length - 0.01f);
            bool lost = left < alive;
            alive = left;
            Draw();
            if (!lost || !isActiveAndEnabled)
                return;
            if (breaking != null)
                StopCoroutine(breaking);
            breaking = StartCoroutine(Break(hearts[alive].rectTransform));
        }

        private void Draw()
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].sprite = i < alive ? whole : broken;
                hearts[i].rectTransform.localScale = Vector3.one;
            }
        }

        private IEnumerator Break(RectTransform heart)
        {
            Vector2 home = heart.anchoredPosition;
            leftHalf.gameObject.SetActive(true);
            rightHalf.gameObject.SetActive(true);
            for (float t = 0f; t < breakTime; t += Time.unscaledDeltaTime)
            {
                float k = t / breakTime;
                float fall = 34f * Mathf.Sin(k * Mathf.PI * 0.6f) - 190f * k * k;
                leftHalf.anchoredPosition = home + new Vector2(-46f * k, fall);
                rightHalf.anchoredPosition = home + new Vector2(46f * k, fall);
                leftHalf.localRotation = Quaternion.Euler(0f, 0f, 70f * k);
                rightHalf.localRotation = Quaternion.Euler(0f, 0f, -70f * k);
                heart.localScale = Vector3.one * (1f + 0.35f * Mathf.Max(0f, 1f - k * 3f));
                yield return null;
            }
            heart.localScale = Vector3.one;
            HideHalves();
            breaking = null;
        }

        private void HideHalves()
        {
            leftHalf.gameObject.SetActive(false);
            rightHalf.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (alive == 1)
                hearts[0].rectTransform.localScale = Vector3.one * (1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)));
        }
    }
}
