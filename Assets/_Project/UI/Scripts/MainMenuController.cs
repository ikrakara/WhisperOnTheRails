using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace WhisperOnTheRails.UI
{
    // Main menu: Play loads the first level, Quit closes the game. The Play button is selected on open,
    // so the menu works with keyboard and gamepad.
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] private string firstLevelScene = "L1";
        [SerializeField] private Button playButton;
        [SerializeField] private Button quitButton;

        private void Awake()
        {
            Time.timeScale = 1f;
            if (playButton != null)
            {
                playButton.onClick.AddListener(Play);
            }
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(Quit);
            }
        }

        private IEnumerator Start()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem != null)
            {
                eventSystem.SetSelectedGameObject(null);
            }
            yield return null;
            if (eventSystem != null && playButton != null)
            {
                eventSystem.SetSelectedGameObject(playButton.gameObject);
            }
        }

        public void Play()
        {
            SceneManager.LoadScene(firstLevelScene);
        }

        public void Quit()
        {
            Debug.Log("[MainMenuController] Quit");
            Application.Quit();
        }
    }
}
