using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // The wooden sign in the upper middle of the screen for short news with a picture:
    // a delivered letter, the last minute. Several messages wait for each other.
    public sealed class HudBanner : MonoBehaviour
    {
        [SerializeField, Tooltip("The sign itself; hidden while there is no message")] private RectTransform sign;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text text;
        [SerializeField] private float showTime = 1.8f;
        [SerializeField] private float swingTime = 0.25f;

        private readonly Queue<(Sprite icon, string text)> waiting = new Queue<(Sprite, string)>();
        private Coroutine routine;

        private void Awake() => sign.gameObject.SetActive(false);

        private void OnDisable()
        {
            routine = null;
            waiting.Clear();
            if (sign != null)
                sign.gameObject.SetActive(false);
        }

        public void Show(Sprite picture, string message)
        {
            waiting.Enqueue((picture, message));
            if (routine == null && isActiveAndEnabled)
                routine = StartCoroutine(Play());
        }

        private IEnumerator Play()
        {
            while (waiting.Count > 0)
            {
                (Sprite picture, string message) = waiting.Dequeue();
                icon.sprite = picture;
                icon.preserveAspect = true;
                text.text = message;
                sign.gameObject.SetActive(true);
                for (float t = 0f; t < swingTime; t += Time.unscaledDeltaTime)
                {
                    float k = t / swingTime;
                    SetScale(k < 0.7f ? Mathf.Lerp(0f, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f));
                    yield return null;
                }
                SetScale(1f);
                yield return new WaitForSecondsRealtime(showTime);
                for (float t = 0f; t < 0.15f; t += Time.unscaledDeltaTime)
                {
                    SetScale(1f - t / 0.15f);
                    yield return null;
                }
                sign.gameObject.SetActive(false);
            }
            routine = null;
        }

        // The sign folds open and closed like a board on a hinge.
        private void SetScale(float height) => sign.localScale = new Vector3(1f, height, 1f);
    }
}
