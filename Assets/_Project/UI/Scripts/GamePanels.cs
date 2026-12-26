using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // Shows the Pause, LevelComplete, Victory and GameOver panels from OnStateChanged and wires their buttons
    // to the GameStateManager. When a panel opens its first button is selected, so keyboard and gamepad work
    // without a mouse. Runs on unscaled time (the game is frozen while a panel is open).
    public class GamePanels : MonoBehaviour
    {
        [SerializeField] private GameStateManager gameState;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnStateChanged")]
        private GameStateEventChannel onStateChanged;

        [Header("Panels")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject levelCompletePanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Buttons (the first one of each panel is selected when it opens)")]
        [SerializeField] private Button pauseResume;
        [SerializeField] private Button pauseRestart;
        [SerializeField] private Button pauseMainMenu;
        [SerializeField] private Button levelCompleteContinue;
        [SerializeField] private Button levelCompleteRestart;
        [SerializeField] private Button levelCompleteMainMenu;
        [SerializeField] private Button victoryRestart;
        [SerializeField] private Button victoryMainMenu;
        [SerializeField] private Button gameOverRestart;
        [SerializeField] private Button gameOverMainMenu;

        [Header("The next level, next to Level Complete")]
        [SerializeField] private string nextStopName = "2  \u00b7  Midnight Snow";
        [SerializeField] private string nextStopNews = "Level 2 is open now";
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Tooltip("The padlock springs open")] private AudioClip unlockSound;

        [SerializeField, Tooltip("The end of the story, below the Victory card")] private string endingText = "Everyone is at the party, thanks to Pip!";

        private LevelEndShow completeShow;
        private LevelEndShow victoryShow;

        private void Awake()
        {
            HideAll();
            EndCardLook.Dress(levelCompletePanel, "complete");
            EndCardLook.Dress(victoryPanel, "victory");
            EndCardLook.Dress(gameOverPanel, "over");
            completeShow = LevelEndShow.AddTo(levelCompletePanel);
            if (completeShow != null)
            {
                completeShow.AddNextStop(nextStopName, nextStopNews, audioSource, unlockSound);
            }
            victoryShow = LevelEndShow.AddTo(victoryPanel);
            if (victoryShow != null)
            {
                victoryShow.AddEnding(endingText);
            }
            if (gameState == null)
            {
                Debug.LogError($"[GamePanels] '{name}' has no GameStateManager assigned.", this);
                return;
            }

            Bind(pauseResume, gameState.Resume);
            Bind(pauseRestart, gameState.Restart);
            Bind(pauseMainMenu, gameState.LoadMainMenu);
            Bind(levelCompleteContinue, gameState.LoadNextLevel);
            Bind(levelCompleteRestart, gameState.Restart);
            Bind(levelCompleteMainMenu, gameState.LoadMainMenu);
            Bind(victoryRestart, gameState.PlayAgain);   // "Play Again" starts from the first level
            Bind(victoryMainMenu, gameState.LoadMainMenu);
            Bind(gameOverRestart, gameState.Restart);
            Bind(gameOverMainMenu, gameState.LoadMainMenu);
        }

        private void OnEnable()
        {
            if (onStateChanged != null)
            {
                onStateChanged.Raised += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            if (onStateChanged != null)
            {
                onStateChanged.Raised -= HandleStateChanged;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            HideAll();

            GameObject panel = null;
            Button firstButton = null;
            switch (state)
            {
                case GameState.Paused:
                    panel = pausePanel;
                    firstButton = pauseResume;
                    break;
                case GameState.LevelComplete:
                    panel = levelCompletePanel;
                    firstButton = levelCompleteContinue;
                    break;
                case GameState.Victory:
                    panel = victoryPanel;
                    firstButton = victoryRestart;
                    break;
                case GameState.GameOver:
                    panel = gameOverPanel;
                    firstButton = gameOverRestart;
                    break;
            }

            if (panel != null)
            {
                panel.SetActive(true);
                panel.transform.parent.SetAsLastSibling(); // nothing may cover it, like a hint that is still open
                LevelEndShow show = state == GameState.LevelComplete ? completeShow : state == GameState.Victory ? victoryShow : null;
                StartCoroutine(Present(show, firstButton));
            }
        }

        // The end of a level is a small show; its buttons work only after it.
        private IEnumerator Present(LevelEndShow show, Button firstButton)
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
            if (show != null)
            {
                yield return show.Play(gameState.HeartsLeft, gameState.SecondsLeft, gameState.FirstWin, gameState.NewRecord);
            }
            yield return SelectNextFrame(firstButton);
        }

        // Clear first, then select on the next frame; selecting in the same frame the panel opens is unreliable.
        private IEnumerator SelectNextFrame(Button button)
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null)
            {
                eventSystem.SetSelectedGameObject(null);
            }
            yield return null;
            if (eventSystem != null && button != null)
            {
                eventSystem.SetSelectedGameObject(button.gameObject);
            }
        }

        private void HideAll()
        {
            SetActive(pausePanel, false);
            SetActive(levelCompletePanel, false);
            SetActive(victoryPanel, false);
            SetActive(gameOverPanel, false);
        }

        private static void SetActive(GameObject panel, bool active)
        {
            if (panel != null)
            {
                panel.SetActive(active);
            }
        }

        private static void Bind(Button button, UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }
    }
}
