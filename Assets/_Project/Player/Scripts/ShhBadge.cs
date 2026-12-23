using System.Collections;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A round "Shh! Be quiet!" badge with Pip holding a paw to his mouth.
    // It pops up once when the intro cards close, and once more (smaller) the first time Pip gets LOUD.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ShhBadge : MonoBehaviour
    {
        [SerializeField] private RectTransform badge;
        [SerializeField] private float showTime = 2.6f;
        [SerializeField] private float reminderScale = 0.6f;

        private CanvasGroup group;
        private bool reminded;
        private Coroutine running;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        private void OnEnable()
        {
            IntroCards.Finished += OnStart;
            EarMeter.WentLoud += OnLoud;
        }

        private void OnDisable()
        {
            IntroCards.Finished -= OnStart;
            EarMeter.WentLoud -= OnLoud;
        }

        private void OnStart() => Play(1f, showTime);

        private void OnLoud()
        {
            if (reminded || Time.timeSinceLevelLoad < 2f)
                return;
            reminded = true;
            Play(reminderScale, showTime * 0.6f);
        }

        private void Play(float size, float hold)
        {
            if (running != null)
                StopCoroutine(running);
            running = StartCoroutine(Show(size, hold));
        }

        private IEnumerator Show(float size, float hold)
        {
            const float pop = 0.3f;
            for (float t = 0f; t < pop; t += Time.unscaledDeltaTime)
            {
                float k = t / pop;
                float s = k < 0.7f ? Mathf.Lerp(0.3f, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f);
                badge.localScale = Vector3.one * s * size;
                group.alpha = Mathf.Clamp01(k * 2f);
                yield return null;
            }
            badge.localScale = Vector3.one * size;
            group.alpha = 1f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                badge.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 3f);
                yield return null;
            }
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.4f;
                yield return null;
            }
            group.alpha = 0f;
            running = null;
        }
    }
}
