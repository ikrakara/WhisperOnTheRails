using UnityEngine;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Core
{
    // Live values of the train in the current scene; NPCs and UI read the train only through this component.
    // This is the only class that calls TrainAnchor.Register / Unregister.
    [DisallowMultipleComponent]
    public class TrainRuntimeState : MonoBehaviour
    {
        [SerializeField, Tooltip("Shared registry asset: Core/SharedAssets/Registries/TrainAnchor")]
        private TrainAnchor anchor;

        [SerializeField, Tooltip("Data/Train/TrainData; noise and stop thresholds come from here")]
        private TrainData data;

        private Rigidbody2D body;
        private IDamageable damageable;
        private float currentSpeed;
        private bool isAirborne;
        private bool isInvulnerable;
        private bool isHidden;
        private bool isUnnoticed;
        private StationId currentStation;
        private float hornTimeLeft;

        // Rigidbody2D position; falls back to the transform when there is no Rigidbody2D (TrainDummy).
        public Vector2 Position => body != null ? body.position : (Vector2)transform.position;

        public float CurrentSpeed => currentSpeed;

        public float NoiseRadius
        {
            get
            {
                if (data == null)
                {
                    return 0f;
                }

                float radius = currentSpeed * data.noiseMultiplier;
                if (hornTimeLeft > 0f)
                {
                    radius = Mathf.Max(radius, data.hornNoiseRadius);
                }
                return radius;
            }
        }

        public bool IsAirborne => isAirborne;

        public bool IsInvulnerable => isInvulnerable;

        // True while the player hides (Pip in a bush). Sight checks should ignore a hidden player; noise is still heard.
        public bool IsHidden => isHidden;

        // True for a moment after the player fell into a pit: no NPC sees, hears or follows him.
        public bool IsUnnoticed => isUnnoticed;

        public bool IsStopped => data != null ? currentSpeed < data.stopSpeedThreshold : currentSpeed <= 0f;

        public StationId CurrentStation => currentStation;

        // Null when the train has no IDamageable or it was destroyed.
        public IDamageable Damageable => (damageable as UnityEngine.Object) != null ? damageable : null;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            damageable = GetComponent<IDamageable>();

            if (anchor == null)
            {
                Debug.LogError($"[TrainRuntimeState] '{name}' has no TrainAnchor assigned; NPCs will not find the train.", this);
            }
            if (data == null)
            {
                Debug.LogError($"[TrainRuntimeState] '{name}' has no TrainData assigned; NoiseRadius stays 0.", this);
            }
        }

        private void OnEnable()
        {
            if (anchor != null)
            {
                anchor.Register(this);
            }
        }

        private void OnDisable()
        {
            if (anchor != null)
            {
                anchor.Unregister(this);
            }
        }

        private void Update()
        {
            // Scaled time: the horn window freezes while the game is paused.
            if (hornTimeLeft > 0f)
            {
                hornTimeLeft = Mathf.Max(0f, hornTimeLeft - Time.deltaTime);
            }
        }

        public void SetSpeed(float speed)
        {
            currentSpeed = Mathf.Max(0f, speed);
        }

        public void SetAirborne(bool airborne)
        {
            isAirborne = airborne;
        }

        public void SetInvulnerable(bool invulnerable)
        {
            isInvulnerable = invulnerable;
        }

        public void SetHidden(bool hidden)
        {
            isHidden = hidden;
        }

        public void SetUnnoticed(bool unnoticed)
        {
            isUnnoticed = unnoticed;
        }

        public void SetCurrentStation(StationId station)
        {
            currentStation = station;
        }

        // true starts a window of TrainData.hornActiveTime seconds; false ends it at once.
        public void SetHornActive(bool active)
        {
            hornTimeLeft = active && data != null ? data.hornActiveTime : 0f;
        }
    }
}
