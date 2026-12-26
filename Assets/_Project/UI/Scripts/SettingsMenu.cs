using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // Settings card (Resources/SettingsMenu), the same one in the main menu and in the pause menu: music, sound effects,
    // full screen and the key bar. Everything works at once and is saved. The sliders are VolumeSliders.
    public sealed class SettingsMenu : MonoBehaviour
    {
        private const string Prefab = "SettingsMenu";
        private const int WindowWidth = 1280;
        private const int WindowHeight = 720;

        [SerializeField] private Button doneButton;
        [SerializeField] private Button fullScreenButton;
        [SerializeField] private Button keyHintsButton;
        [SerializeField] private Sprite switchOn;
        [SerializeField] private Sprite switchOff;

        private Selectable openedBy;
        private GameStateManager game; // null in the main menu
        private bool fullScreen;
        private bool closing;

        public static void Open(Transform canvas, Selectable button)
        {
            var menu = Instantiate(Resources.Load<SettingsMenu>(Prefab), canvas, false);
            menu.openedBy = button;
        }

        private void Awake()
        {
            fullScreen = Screen.fullScreen;
            game = FindFirstObjectByType<GameStateManager>();
            if (game != null)
                game.PauseLocked = true; // Esc closes this card, not the pause menu behind it
            doneButton.onClick.AddListener(Close);
            fullScreenButton.onClick.AddListener(SwitchFullScreen);
            keyHintsButton.onClick.AddListener(SwitchKeyHints);
            Draw();
        }

        private IEnumerator Start()
        {
            yield return null;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(doneButton.gameObject);
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keys != null && keys.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
                Close();
        }

        private void SwitchFullScreen()
        {
            fullScreen = !fullScreen;
            if (fullScreen)
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution(WindowWidth, WindowHeight, FullScreenMode.Windowed);
            Draw();
        }

        private void SwitchKeyHints()
        {
            KeyFooter.ShowKeys = !KeyFooter.ShowKeys;
            Draw();
        }

        private void Draw()
        {
            fullScreenButton.image.sprite = fullScreen ? switchOn : switchOff;
            keyHintsButton.image.sprite = KeyFooter.ShowKeys ? switchOn : switchOff;
        }

        private void Close()
        {
            if (!closing)
                StartCoroutine(CloseNextFrame());
        }

        private IEnumerator CloseNextFrame()
        {
            closing = true;
            yield return null; // the same Esc must not reach the pause menu
            if (game != null)
                game.PauseLocked = false;
            if (openedBy != null)
                openedBy.Select();
            Destroy(gameObject);
        }
    }
}
