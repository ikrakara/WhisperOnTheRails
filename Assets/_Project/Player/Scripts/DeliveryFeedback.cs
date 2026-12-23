using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Makes a delivery felt: a wooden sign with a stamped letter, a chime and hearts rising from Pip.
    public sealed class DeliveryFeedback : MonoBehaviour
    {
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private HudBanner banner;
        [SerializeField] private Sprite deliveredPicture;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip chime;
        [SerializeField] private Transform player;
        [SerializeField] private Sprite heart;
        [SerializeField] private int heartCount = 7;

        private void OnEnable()
        {
            if (onDeliveryCompleted != null)
                onDeliveryCompleted.Raised += OnDelivered;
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
            if (banner != null)
                banner.Show(deliveredPicture, "Invitation delivered!");
            if (player != null && heart != null)
                for (int i = 0; i < heartCount; i++)
                    StartCoroutine(Heart(i));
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
