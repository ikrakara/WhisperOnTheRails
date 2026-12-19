using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Train
{
    // Jump with jump buffering: a press made shortly before a jump is allowed again (landing + cooldown)
    // is stored and fires as soon as it is allowed. Only the visual child moves; the physics body stays on the rail.
    [RequireComponent(typeof(TrainRuntimeState), typeof(TrainInput))]
    [DisallowMultipleComponent]
    public class TrainJump : MonoBehaviour
    {
        [SerializeField] private TrainData data;
        [SerializeField, Tooltip("Child that carries the sprite (TrainVisual)")]
        private Transform visual;
        [SerializeField, Tooltip("Optional: Core/SharedAssets/Channels/OnJump")]
        private VoidEventChannel onJump;

        private TrainRuntimeState state;
        private TrainInput input;

        private bool airborne;
        private float airTime;
        private float cooldownLeft;
        private float bufferLeft;
        private float bufferLabelLeft;

        public bool IsAirborne => airborne;

        // True for TrainData.jumpBufferLabelTime after a press was buffered (shown as JUMP BUFFERED on the overlay).
        public bool ShowJumpBuffered => bufferLabelLeft > 0f;

        private bool CanJump => !airborne && cooldownLeft <= 0f;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
            input = GetComponent<TrainInput>();

            if (data == null)
            {
                Debug.LogError($"[TrainJump] '{name}' has no TrainData assigned.", this);
            }
            if (visual == null)
            {
                Debug.LogWarning($"[TrainJump] '{name}' has no visual child assigned; the jump will not be visible.", this);
            }
        }

        private void OnDisable()
        {
            if (airborne)
            {
                Land();
            }
        }

        private void Update()
        {
            if (data == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            cooldownLeft = Mathf.Max(0f, cooldownLeft - dt);
            bufferLeft = Mathf.Max(0f, bufferLeft - dt);
            bufferLabelLeft = Mathf.Max(0f, bufferLabelLeft - dt);

            if (input.JumpPressed)
            {
                if (CanJump)
                {
                    StartJump();
                }
                else
                {
                    // Too early: remember the press for a short time instead of dropping it.
                    bufferLeft = data.jumpBufferTime;
                    bufferLabelLeft = data.jumpBufferLabelTime;
                }
            }
            else if (bufferLeft > 0f && CanJump)
            {
                bufferLeft = 0f;
                StartJump();
            }

            if (airborne)
            {
                UpdateAirborne(dt);
            }
        }

        private void StartJump()
        {
            airborne = true;
            airTime = 0f;
            state.SetAirborne(true);
            if (onJump != null)
            {
                onJump.Raise();
            }
        }

        private void UpdateAirborne(float dt)
        {
            airTime += dt;
            float normalized = airTime / data.jumpDuration;
            if (normalized >= 1f)
            {
                Land();
                return;
            }
            SetHeight(data.jumpHeightCurve.Evaluate(normalized) * data.jumpHeight);
        }

        private void Land()
        {
            airborne = false;
            state.SetAirborne(false);
            cooldownLeft = data != null ? data.jumpCooldown : 0f;
            SetHeight(0f);
        }

        private void SetHeight(float height)
        {
            if (visual != null)
            {
                visual.localPosition = new Vector3(0f, height, 0f);
            }
        }
    }
}
