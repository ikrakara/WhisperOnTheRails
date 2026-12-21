using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WhisperOnTheRails.Player
{
    // The story card at the start of a level: the game waits (time scale 0) until the player
    // presses a key, then the card fades out.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class StoryCard : MonoBehaviour
    {
        [SerializeField] private float minShowTime = 1f;
        [SerializeField] private float fadeTime = 0.4f;

        private CanvasGroup group;

        private IEnumerator Start()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 1f;
            yield return null; // let the game state start first, then hold time
            Time.timeScale = 0f;

            float shown = 0f;
            while (shown < minShowTime || !AnyPressed())
            {
                shown += Time.unscaledDeltaTime;
                yield return null;
            }

            Time.timeScale = 1f;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / fadeTime;
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private static bool AnyPressed()
        {
            if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                return true;
            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }
    }
}
