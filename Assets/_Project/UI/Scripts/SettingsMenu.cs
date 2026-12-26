using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.UI
{
    // Settings card (Resources/SettingsMenu), the same one in the main menu and in the pause menu: music, sound effects,
    // full screen, the key bar, the shaking screen and, in the main menu only, a new start for the level progress.
    // Everything works at once and is saved. The sliders are VolumeSliders.
    public sealed class SettingsMenu : MonoBehaviour
    {
        private const string Prefab = "SettingsMenu";
        private const int WindowWidth = 1280;
        private const int WindowHeight = 720;
        private const float AskTime = 4f;

        [SerializeField] private Button doneButton;
        [SerializeField] private Button fullScreenButton;
        [SerializeField] private Button keyHintsButton;
        [SerializeField] private Button shakeButton;
        [SerializeField, Tooltip("Asks once more before it clears anything")] private Button resetButton;
        [SerializeField] private TMP_Text resetLabel;
        [SerializeField] private Sprite switchOn;
        [SerializeField] private Sprite switchOff;

        private Selectable openedBy;
        private GameStateManager game; // null in the main menu
        private bool fullScreen;
        private bool closing;
        private string resetText;
        private float askUntil = -1f; // the first click on Reset waits this long for the second one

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
            shakeButton.onClick.AddListener(SwitchShake);
            resetButton.onClick.AddListener(ClearProgress);
            resetText = resetLabel.text;
            if (game != null) // not in the middle of a level
            {
                resetButton.gameObject.SetActive(false);
                var done = (RectTransform)doneButton.transform;
                done.anchoredPosition = new Vector2(0f, done.anchoredPosition.y);
            }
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
            if (askUntil > 0f && Time.unscaledTime > askUntil)
            {
                askUntil = -1f;
                resetLabel.text = resetText;
            }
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

        private void SwitchShake()
        {
            CameraFollow2D.ShakeOn = !CameraFollow2D.ShakeOn;
            Draw();
        }

        private void ClearProgress()
        {
            if (askUntil < 0f)
            {
                askUntil = Time.unscaledTime + AskTime;
                resetLabel.text = "Are you sure?";
                return;
            }
            askUntil = -1f;
            LevelProgress.Clear();
            resetLabel.text = "Progress cleared";
            resetButton.interactable = false;
            doneButton.Select();
        }

        private void SwitchKeyHints()
        {
            KeyFooter.ShowKeys = !KeyFooter.ShowKeys;
            Draw();
        }

        private void Draw()
        {
            fullScreenButton.image.sprite = fullScreen ? switchOn : switchOff;
            shakeButton.image.sprite = CameraFollow2D.ShakeOn ? switchOn : switchOff;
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
