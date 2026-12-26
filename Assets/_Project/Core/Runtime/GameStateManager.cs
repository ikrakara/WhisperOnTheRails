using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace WhisperOnTheRails.Core
{
    // Central game state for one level scene: Playing, Paused, LevelComplete, Victory, GameOver.
    // Listens to delivery, durability and timer events, sets Time.timeScale and publishes OnStateChanged.
    // UI buttons call Resume, Restart, LoadNextLevel and LoadMainMenu. One per scene; no DontDestroyOnLoad.
    [DisallowMultipleComponent]
    public class GameStateManager : MonoBehaviour
    {
        [SerializeField] private LevelData level;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnStateChanged")]
        private GameStateEventChannel onStateChanged;
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private IntEventChannel onDurabilityChanged;
        [SerializeField] private IntEventChannel onTimerTick;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnPlayerBoardedTrain (forest levels: the level ends when Pip boards the train)")]
        private VoidEventChannel onPlayerBoardedTrain;

        private InputAction pauseAction;
        private GameState state = GameState.Playing;
        private bool allDelivered;
        private int health = -1; // last value of OnDurabilityChanged, -1 = nothing happened yet
        private const int HealthPerHeart = 10;
        private const int AllHearts = 3;

        public GameState State => state;
        public LevelData Level => level;
        public int HeartsLeft => health < 0 ? AllHearts : (health + HealthPerHeart - 1) / HealthPerHeart;
        public int SecondsLeft => TryGetComponent(out LevelTimer timer) ? timer.WholeSecondsLeft : 0;
        // The big map holds the pause key while it is open.
        public bool PauseLocked { get; set; }

        private void Awake()
        {
            Time.timeScale = 1f;
            if (level == null)
            {
                Debug.LogError($"[GameStateManager] '{name}' has no LevelData assigned.", this);
            }

            InputActionAsset actions = InputSystem.actions;
            if (actions != null)
            {
                pauseAction = actions.FindAction("Train/Pause", true);
            }
        }

        private void OnEnable()
        {
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised += HandleDeliveryCompleted; }
            if (onDurabilityChanged != null) { onDurabilityChanged.Raised += HandleDurabilityChanged; }
            if (onTimerTick != null) { onTimerTick.Raised += HandleTimerTick; }
            if (onPlayerBoardedTrain != null) { onPlayerBoardedTrain.Raised += HandleBoardedTrain; }
        }

        private void OnDisable()
        {
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised -= HandleDeliveryCompleted; }
            if (onDurabilityChanged != null) { onDurabilityChanged.Raised -= HandleDurabilityChanged; }
            if (onTimerTick != null) { onTimerTick.Raised -= HandleTimerTick; }
            if (onPlayerBoardedTrain != null) { onPlayerBoardedTrain.Raised -= HandleBoardedTrain; }
        }

        private void Start()
        {
            // Published in Start so listeners that subscribed in OnEnable receive it.
            ChangeState(GameState.Playing);
        }

        private void Update()
        {
            // Update still runs at timeScale 0, so the pause key works while paused.
            if (PauseLocked || pauseAction == null || !pauseAction.WasPressedThisFrame())
            {
                return;
            }

            if (state == GameState.Playing)
            {
                Pause();
            }
            else if (state == GameState.Paused)
            {
                Resume();
            }
        }

        public void Pause()
        {
            if (state == GameState.Playing)
            {
                ChangeState(GameState.Paused);
            }
        }

        public void Resume()
        {
            if (state == GameState.Paused)
            {
                ChangeState(GameState.Playing);
            }
        }

        public void Restart()
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }

        // Victory panel: start the whole game again from the first level (Restart reloads only the current level).
        public void PlayAgain()
        {
            LoadScene(level != null && !string.IsNullOrEmpty(level.firstSceneName) ? level.firstSceneName : "L1");
        }

        public void LoadNextLevel()
        {
            if (level != null && !string.IsNullOrEmpty(level.nextSceneName))
            {
                LoadScene(level.nextSceneName);
            }
        }

        public void LoadMainMenu()
        {
            LoadScene(level != null ? level.mainMenuSceneName : "MainMenu");
        }

        private void HandleDeliveryCompleted(int count)
        {
            if (state != GameState.Playing || level == null || count < level.deliveryGoal)
            {
                return;
            }
            allDelivered = true;
            if (level.returnToTrain)
            {
                return; // the level ends when the player boards the train
            }
            CompleteLevel();
        }

        public bool AllDelivered => allDelivered;
        // True when this level was finished for the first time, so the next one has just opened.
        public bool FirstWin { get; private set; }
        // True when this win is better than an earlier one.
        public bool NewRecord { get; private set; }

        private void HandleBoardedTrain()
        {
            if (state == GameState.Playing && allDelivered)
            {
                CompleteLevel();
            }
        }

        private void CompleteLevel()
        {
            FirstWin = !LevelProgress.IsDone(SceneManager.GetActiveScene().name);
            bool best = LevelProgress.Save(SceneManager.GetActiveScene().name, HeartsLeft, SecondsLeft);
            NewRecord = best && !FirstWin;
            ChangeState(string.IsNullOrEmpty(level.nextSceneName) ? GameState.Victory : GameState.LevelComplete);
        }

        private void HandleDurabilityChanged(int current)
        {
            health = current;
            if (state == GameState.Playing && current <= 0)
            {
                ChangeState(GameState.GameOver);
            }
        }

        private void HandleTimerTick(int secondsLeft)
        {
            if (state == GameState.Playing && secondsLeft <= 0)
            {
                ChangeState(GameState.GameOver);
            }
        }

        private void ChangeState(GameState next)
        {
            GameState previous = state;
            state = next;
            Time.timeScale = next == GameState.Playing ? 1f : 0f;
            Debug.Log($"[GameStateManager] {previous} -> {next}", this);
            if (onStateChanged != null)
            {
                onStateChanged.Raise(next);
            }
        }

        private static void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}
