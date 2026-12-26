using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.UI
{
    // Opens the settings card on top of the menu this button belongs to.
    [RequireComponent(typeof(Button))]
    public sealed class SettingsButton : MonoBehaviour
    {
        private void Awake()
        {
            var button = GetComponent<Button>();
            button.onClick.AddListener(() => SettingsMenu.Open(GetComponentInParent<Canvas>().transform, button));
        }
    }
}
