using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The camera work of the opening shot (TrainArrival moves the train and Pip): the camera stays on the
    // train, the lower bars are hidden and the clock waits until the player can walk. Any key plays it faster.
    public sealed class TrainArrivalView : MonoBehaviour
    {
        [SerializeField] private PipMotor pip;
        [SerializeField, Tooltip("What the camera shows during the shot")] private Vector2 viewPoint = new Vector2(-22f, -15.8f);
        [SerializeField] private float viewSize = 4.2f;
        [SerializeField, Tooltip("Bars that would cover the train")] private GameObject[] hiddenBars;

        private const float FastForward = 5f;

        // Raised when Pip stands on the platform and the player takes over.
        public static event Action Finished;

        private IEnumerator Start()
        {
            if (pip == null)
                yield break;

            var clock = FindFirstObjectByType<LevelTimer>();
            if (clock != null)
                clock.enabled = false;
            ShowBars(false);
            CameraFollow2D.Focus(viewPoint, viewSize);

            // TrainArrival takes the control away in its first frame and gives it back at the end.
            yield return null;
            yield return null;
            bool fast = false;
            while (!pip.enabled)
            {
                if (!fast && Time.timeScale == 1f && AnyKey())
                {
                    fast = true;
                    Time.timeScale = FastForward;
                }
                yield return null;
            }

            if (Time.timeScale > 1f)
                Time.timeScale = 1f;
            CameraFollow2D.Release();
            ShowBars(true);
            if (clock != null)
                clock.enabled = true;
            Finished?.Invoke();
        }

        private static bool AnyKey() =>
            (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

        private void ShowBars(bool on)
        {
            if (hiddenBars == null)
                return;
            foreach (GameObject bar in hiddenBars)
                if (bar != null)
                    bar.SetActive(on);
        }
    }
}
