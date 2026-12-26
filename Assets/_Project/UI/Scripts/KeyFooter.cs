using System;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.UI
{
    // The bar at the bottom of the screen: the keys, or one instruction instead of them while there is something to do
    // ("Put the letter in the mailbox"). The settings can hide the keys; instructions still show.
    public sealed class KeyFooter : MonoBehaviour
    {
        private const string HintsKey = "KeyHints";

        [SerializeField] private Image plate;
        [SerializeField] private GameObject keys;

        private bool message;

        private static event Action HintsChanged;

        // Saved, and the bar follows at once.
        public static bool ShowKeys
        {
            get => PlayerPrefs.GetInt(HintsKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(HintsKey, value ? 1 : 0);
                PlayerPrefs.Save();
                HintsChanged?.Invoke();
            }
        }

        private void OnEnable()
        {
            HintsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => HintsChanged -= Refresh;

        public void HasMessage(bool shown)
        {
            message = shown;
            Refresh();
        }

        private void Refresh()
        {
            keys.SetActive(ShowKeys && !message);
            plate.enabled = ShowKeys || message;
        }
    }
}
