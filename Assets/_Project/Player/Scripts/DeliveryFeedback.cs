using System.Collections;
using TMPro;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Makes a delivery felt: a "Invitation delivered!" popup, a chime and hearts rising from Pip.
    public sealed class DeliveryFeedback : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private TMP_Text popup;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip chime;
        [SerializeField] private Transform player;
        [SerializeField] private Sprite heart;
        [SerializeField] private int heartCount = 7;

        private Coroutine popupRoutine;

        private void OnEnable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised += OnDelivered;
            if (popup != null)
                popup.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised -= OnDelivered;
        }

        private void OnDelivered(int count)
        {
            if (audioSource != null && chime != null)
                audioSource.PlayOneShot(chime);
            if (popup != null)
            {
                if (popupRoutine != null)
                    StopCoroutine(popupRoutine);
                popupRoutine = StartCoroutine(ShowPopup());
            }
            if (player != null && heart != null)
                for (int i = 0; i < heartCount; i++)
                    StartCoroutine(Heart(i));
        }

        private IEnumerator ShowPopup()
        {
            popup.gameObject.SetActive(true);
            popup.text = "Invitation delivered!";
            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
            {
                float pop = t < 0.2f ? Mathf.Lerp(0.6f, 1.15f, t / 0.2f) : Mathf.Lerp(1.15f, 1f, Mathf.Min(1f, (t - 0.2f) / 0.2f));
                popup.transform.localScale = Vector3.one * pop;
                popup.alpha = t < 1.5f ? 1f : 1f - (t - 1.5f) / 0.5f;
                yield return null;
            }
            popup.gameObject.SetActive(false);
        }

        private IEnumerator Heart(int index)
        {
            var go = new GameObject("Heart");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = heart;
            sr.sortingLayerName = "Overlay";
            Vector3 start = player.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.8f, 0f);
            float drift = Random.Range(-0.6f, 0.6f);
            yield return new WaitForSeconds(index * 0.06f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                go.transform.position = start + new Vector3(drift * t, t * 1.4f, 0f);
                sr.color = new Color(1f, 1f, 1f, 1f - t / 1.2f);
                yield return null;
            }
            Destroy(go);
        }
    }
}
