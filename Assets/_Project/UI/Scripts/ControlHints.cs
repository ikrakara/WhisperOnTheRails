using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // In-game control prompts in Level 1: the controls card is shown from the start and fades out
    // after the first delivery, when the player has used every control at least once.
    // Fading uses unscaled time (UI only), so it also finishes if the game is paused.
    [RequireComponent(typeof(CanvasGroup))]
    [DisallowMultipleComponent]
    public class ControlHints : MonoBehaviour
    {
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDeliveryCompleted")]
        private IntEventChannel onDeliveryCompleted;
        [SerializeField, Min(1)]
        private int hideAfterDeliveries = 1;
        [SerializeField, Min(0f)]
        private float fadeTime = 0.6f;

        private CanvasGroup group;
        private bool fading;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;      // prompts are only information, never selected by the keyboard
            group.blocksRaycasts = false;
        }

        private void OnEnable()
        {
            if (onDeliveryCompleted != null)
            {
                onDeliveryCompleted.Raised += HandleDelivery;
            }
        }

        private void OnDisable()
        {
            if (onDeliveryCompleted != null)
            {
                onDeliveryCompleted.Raised -= HandleDelivery;
            }
        }

        private void HandleDelivery(int completed)
        {
            if (!fading && completed >= hideAfterDeliveries)
            {
                fading = true;
                StartCoroutine(FadeOut());
            }
        }

        private IEnumerator FadeOut()
        {
            float time = 0f;
            while (time < fadeTime)
            {
                time += Time.unscaledDeltaTime;
                group.alpha = 1f - time / fadeTime;
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }
}
