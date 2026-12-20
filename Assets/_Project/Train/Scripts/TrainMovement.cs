using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Rail;

namespace WhisperOnTheRails.Train
{
    // Moves the train along its RailPath. Throttle follows TrainData.accelerationCurve, braking is linear,
    // the emergency brake stops the train hard and has a cooldown, closed rail blockers stop it.
    // Writes the speed to TrainRuntimeState.
    [RequireComponent(typeof(Rigidbody2D), typeof(TrainRuntimeState), typeof(TrainInput))]
    [DisallowMultipleComponent]
    public class TrainMovement : MonoBehaviour
    {
        private const float InputDeadZone = 0.1f;

        [SerializeField] private TrainData data;
        [SerializeField] private RailPath railPath;
        [SerializeField, Min(0f), Tooltip("Optional start override (units). 0 = use the RailPath's train start distance")]
        private float startDistance;
        [SerializeField, Tooltip("Optional: Core/SharedAssets/Channels/OnEmergencyBrake")]
        private VoidEventChannel onEmergencyBrake;

        private Rigidbody2D body;
        private TrainRuntimeState state;
        private TrainInput input;

        private float speed;
        private float accelerationTime;   // 0..1 position on the acceleration curve
        private float distance;
        private float emergencyCooldownLeft;
        private bool emergencyRequested;
        private bool emergencyBraking;

        public float Distance => distance;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            state = GetComponent<TrainRuntimeState>();
            input = GetComponent<TrainInput>();

            if (data == null)
            {
                Debug.LogError($"[TrainMovement] '{name}' has no TrainData assigned.", this);
            }
            if (railPath == null)
            {
                // The Train prefab does not reference the Rails prefab (prefabs never reference each other),
                // so in level scenes the path is looked up once here, never every frame.
                railPath = FindFirstObjectByType<RailPath>();
            }
            if (railPath == null)
            {
                Debug.LogError($"[TrainMovement] '{name}' found no RailPath in the scene.", this);
            }
        }

        private void Start()
        {
            distance = startDistance > 0f || railPath == null ? startDistance : railPath.TrainStartDistance;
            if (railPath != null)
            {
                body.position = railPath.GetPoint(distance);
            }
        }

        private void Update()
        {
            // Button presses are caught in Update and used in the next FixedUpdate, so none are lost.
            if (input.EmergencyBrakePressed)
            {
                emergencyRequested = true;
            }
        }

        private void FixedUpdate()
        {
            if (data == null || railPath == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            emergencyCooldownLeft = Mathf.Max(0f, emergencyCooldownLeft - dt);
            HandleEmergencyRequest();
            UpdateSpeed(input.Throttle, dt);
            MoveAlongPath(speed * dt);
            state.SetSpeed(speed);
        }

        private void HandleEmergencyRequest()
        {
            if (!emergencyRequested)
            {
                return;
            }
            emergencyRequested = false;

            if (emergencyCooldownLeft > 0f || speed <= 0f)
            {
                return;
            }

            emergencyBraking = true;
            emergencyCooldownLeft = data.emergencyBrakeCooldown;
            if (onEmergencyBrake != null)
            {
                onEmergencyBrake.Raise();
            }
        }

        private void UpdateSpeed(float throttle, float dt)
        {
            if (emergencyBraking)
            {
                speed = Mathf.Max(0f, speed - data.emergencyBrakeDeceleration * dt);
                emergencyBraking = speed > 0f;
                accelerationTime = TimeForSpeed(speed);
            }
            else if (throttle > InputDeadZone)
            {
                // Walk along the curve: slow start, then faster, as the curve is shaped in TrainData.
                accelerationTime = Mathf.Min(1f, accelerationTime + throttle * dt / data.timeToMaxSpeed);
                speed = data.accelerationCurve.Evaluate(accelerationTime) * data.maxSpeed;
            }
            else if (throttle < -InputDeadZone)
            {
                speed = Mathf.Max(0f, speed + throttle * data.brakeDeceleration * dt);
                accelerationTime = TimeForSpeed(speed);
            }
            // No input: the train keeps its speed.
        }

        private void MoveAlongPath(float step)
        {
            // A closed barrier ahead: stop exactly at its stop point; W does nothing until it opens.
            if (railPath.TryGetBlockingStop(distance, step, out float stopAt))
            {
                distance = stopAt;
                speed = 0f;
                accelerationTime = 0f;
                body.MovePosition(railPath.GetPoint(distance));
                return;
            }

            distance += step;

            if (railPath.Loop && railPath.Length > 0f)
            {
                distance = Mathf.Repeat(distance, railPath.Length);
            }
            else if (distance >= railPath.Length)
            {
                distance = railPath.Length;
                speed = 0f;
                accelerationTime = 0f;
            }

            body.MovePosition(railPath.GetPoint(distance));
        }

        // Finds the curve time that gives this speed (binary search; the curve must rise from 0 to 1).
        private float TimeForSpeed(float targetSpeed)
        {
            float target = data.maxSpeed > 0f ? targetSpeed / data.maxSpeed : 0f;
            float low = 0f;
            float high = 1f;
            for (int i = 0; i < 16; i++)
            {
                float mid = (low + high) * 0.5f;
                if (data.accelerationCurve.Evaluate(mid) < target)
                {
                    low = mid;
                }
                else
                {
                    high = mid;
                }
            }
            return high;
        }
    }
}
