using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Rail;

namespace WhisperOnTheRails.Train
{
    // Moves the train along the rail network. Throttle follows TrainData.accelerationCurve, braking is linear,
    // the emergency brake stops the train hard and has a cooldown, closed rail blockers stop it.
    // At the end of a path the train continues into the next path or, at a junction, into the exit the player
    // chose (input buffer 0.6 s before the switch, late-choice window 0.15 s after it). Writes the speed to TrainRuntimeState.
    [RequireComponent(typeof(Rigidbody2D), typeof(TrainRuntimeState), typeof(TrainInput))]
    [DisallowMultipleComponent]
    public class TrainMovement : MonoBehaviour
    {
        private const float InputDeadZone = 0.1f;
        private const int MaxPathChangesPerStep = 8;

        [SerializeField] private TrainData data;
        [SerializeField, Tooltip("Optional start path. Empty = the RailNetwork's start path in the scene")]
        private RailPath railPath;
        [SerializeField, Min(0f), Tooltip("Optional start override (units). 0 = use the start path's train start distance")]
        private float startDistance;
        [SerializeField, Tooltip("Optional: Core/SharedAssets/Channels/OnEmergencyBrake")]
        private VoidEventChannel onEmergencyBrake;

        private Rigidbody2D body;
        private TrainRuntimeState state;
        private TrainInput input;

        private RailPath currentPath;
        private float speed;
        private float accelerationTime;   // 0..1 position on the acceleration curve
        private float distance;           // distance along currentPath
        private float emergencyCooldownLeft;
        private bool emergencyRequested;
        private bool emergencyBraking;

        // Junction input: the last direction pressed and when (scaled time).
        private int storedDirection;
        private float storedTime = float.NegativeInfinity;
        // The junction passed most recently, for the late-choice window.
        private Junction lastJunction;
        private JunctionExit lastExit;
        private float lastSwitchTime = float.NegativeInfinity;

        public float Distance => distance;
        public RailPath CurrentPath => currentPath;

        // -1 left, 1 right, 0 nothing stored; shown on the F1 train line.
        public int StoredJunctionDirection =>
            data != null && storedDirection != 0 && Time.time - storedTime <= data.junctionInputBuffer ? storedDirection : 0;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            state = GetComponent<TrainRuntimeState>();
            input = GetComponent<TrainInput>();

            if (data == null)
            {
                Debug.LogError($"[TrainMovement] '{name}' has no TrainData assigned.", this);
            }

            currentPath = railPath;
            if (currentPath == null)
            {
                // The Train prefab does not reference the Rails prefab (prefabs never reference each other),
                // so in level scenes the network is looked up once here, never every frame.
                RailNetwork network = FindFirstObjectByType<RailNetwork>();
                currentPath = network != null ? network.StartPath : FindFirstObjectByType<RailPath>();
            }
            if (currentPath == null)
            {
                Debug.LogError($"[TrainMovement] '{name}' found no RailPath in the scene.", this);
            }
        }

        private void Start()
        {
            distance = startDistance > 0f || currentPath == null ? startDistance : currentPath.TrainStartDistance;
            if (currentPath != null)
            {
                body.position = currentPath.GetPoint(distance);
            }
        }

        private void Update()
        {
            // Button presses are caught in Update and used in the next FixedUpdate, so none are lost.
            if (input.EmergencyBrakePressed)
            {
                emergencyRequested = true;
            }

            int direction = input.SteerPressedDirection;
            if (direction != 0)
            {
                storedDirection = direction;
                storedTime = Time.time;
            }
        }

        private void FixedUpdate()
        {
            if (data == null || currentPath == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            emergencyCooldownLeft = Mathf.Max(0f, emergencyCooldownLeft - dt);
            HandleEmergencyRequest();
            ApplyLateChoice();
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

        // Late-choice window: a direction pressed shortly after the switch still counts. Both exits share
        // their first tile, so the train moves to the other exit at the same distance, without rewinding.
        private void ApplyLateChoice()
        {
            if (lastJunction == null || storedDirection == 0)
            {
                return;
            }
            if (storedTime < lastSwitchTime || storedTime - lastSwitchTime > data.junctionLateChoiceWindow)
            {
                return;
            }

            JunctionExit wanted = storedDirection < 0 ? JunctionExit.Left : JunctionExit.Right;
            storedDirection = 0;

            bool stillOnSharedTile = currentPath == lastJunction.GetExit(lastExit) && distance <= lastJunction.SharedLength;
            RailPath other = lastJunction.GetExit(wanted);
            if (wanted == lastExit || !stillOnSharedTile || other == null)
            {
                return;
            }

            currentPath = other;
            lastExit = wanted;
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
            if (currentPath.TryGetBlockingStop(distance, step, out float stopAt))
            {
                distance = stopAt;
                StopTrain();
                body.MovePosition(currentPath.GetPoint(distance));
                return;
            }

            distance += step;
            CrossPathEnds();
            body.MovePosition(currentPath.GetPoint(distance));
        }

        // Carries the distance past the end of a path into the following path (next or junction exit).
        private void CrossPathEnds()
        {
            for (int i = 0; i < MaxPathChangesPerStep; i++)
            {
                if (currentPath.Loop && currentPath.Length > 0f)
                {
                    distance = Mathf.Repeat(distance, currentPath.Length);
                    return;
                }
                if (distance < currentPath.Length)
                {
                    return;
                }

                RailPath following = ChooseFollowingPath(currentPath);
                if (following == null)
                {
                    // End of the line.
                    distance = currentPath.Length;
                    StopTrain();
                    return;
                }

                distance -= currentPath.Length;
                currentPath = following;
            }
        }

        private RailPath ChooseFollowingPath(RailPath path)
        {
            Junction junction = path.JunctionAtEnd;
            if (junction == null)
            {
                return path.Next;
            }

            // Input buffer: a direction pressed up to junctionInputBuffer seconds before the switch is applied here.
            JunctionExit exit = junction.DefaultExit;
            if (storedDirection != 0 && Time.time - storedTime <= data.junctionInputBuffer)
            {
                exit = storedDirection < 0 ? JunctionExit.Left : JunctionExit.Right;
                storedDirection = 0;
            }

            lastJunction = junction;
            lastExit = exit;
            lastSwitchTime = Time.time;
            return junction.GetExit(exit);
        }

        private void StopTrain()
        {
            speed = 0f;
            accelerationTime = 0f;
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
