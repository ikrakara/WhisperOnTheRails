using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Level countdown in scaled time (freezes on pause). Raises OnTimerTick only when the whole second changes;
    // an acorn pickup (OnPickup) adds LevelData.pickupBonusSeconds.
    [DisallowMultipleComponent]
    public class LevelTimer : MonoBehaviour
    {
        [SerializeField] private LevelData level;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnTimerTick")]
        private IntEventChannel onTimerTick;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnPickup")]
        private VoidEventChannel onPickup;

        private float secondsLeft;
        private int lastWholeSeconds;
        private bool running = true;

        public float SecondsLeft => secondsLeft;
        public int WholeSecondsLeft => Mathf.CeilToInt(secondsLeft);

        private void Awake()
        {
            if (level == null)
            {
                Debug.LogError($"[LevelTimer] '{name}' has no LevelData assigned.", this);
                running = false;
                return;
            }
            secondsLeft = level.timeLimit;
            lastWholeSeconds = WholeSecondsLeft;
        }

        private void OnEnable()
        {
            if (onPickup != null)
            {
                onPickup.Raised += AddPickupBonus;
            }
        }

        private void OnDisable()
        {
            if (onPickup != null)
            {
                onPickup.Raised -= AddPickupBonus;
            }
        }

        private void Update()
        {
            if (!running)
            {
                return;
            }

            secondsLeft = Mathf.Max(0f, secondsLeft - Time.deltaTime);
            PublishIfChanged();
            if (secondsLeft <= 0f)
            {
                running = false;
            }
        }

        private void AddPickupBonus()
        {
            if (!running || level == null)
            {
                return;
            }
            secondsLeft += level.pickupBonusSeconds;
            PublishIfChanged();
        }

        private void PublishIfChanged()
        {
            int whole = WholeSecondsLeft;
            if (whole == lastWholeSeconds)
            {
                return;
            }
            lastWholeSeconds = whole;
            if (onTimerTick != null)
            {
                onTimerTick.Raise(whole);
            }
        }
    }
}
