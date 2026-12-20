using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.AI
{
    // Keyboard-driven test train for Sandbox_Sema only; drives TrainRuntimeState without registering on TrainAnchor.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(TrainRuntimeState))]
    public sealed class TrainDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private TrainRuntimeState trainState;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float fakeJumpDuration = 0.6f;
        [SerializeField] private StationId testStation;
        [SerializeField] private VoidEventChannel onHorn;

        private Vector2 inputVector;
        private float jumpTimer;
        private bool stoppedAtStation;

        private void Awake()
        {
            if (trainState == null)
                trainState = GetComponent<TrainRuntimeState>();
            if (body == null)
                body = GetComponent<Rigidbody2D>();

            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            if (kb.qKey.wasPressedThisFrame)
            {
                stoppedAtStation = !stoppedAtStation;
                trainState.SetCurrentStation(stoppedAtStation ? testStation : null);
            }

            inputVector = Vector2.zero;
            if (!stoppedAtStation)
            {
                if (kb.wKey.isPressed) inputVector.y += 1f;
                if (kb.sKey.isPressed) inputVector.y -= 1f;
                if (kb.aKey.isPressed) inputVector.x -= 1f;
                if (kb.dKey.isPressed) inputVector.x += 1f;
                inputVector = Vector2.ClampMagnitude(inputVector, 1f);
            }

            trainState.SetSpeed(inputVector.magnitude * moveSpeed);

            if (kb.spaceKey.wasPressedThisFrame && jumpTimer <= 0f)
            {
                jumpTimer = fakeJumpDuration;
                trainState.SetAirborne(true);
            }

            if (jumpTimer > 0f)
            {
                jumpTimer -= Time.deltaTime;
                if (jumpTimer <= 0f)
                    trainState.SetAirborne(false);
            }

            if (kb.hKey.wasPressedThisFrame)
            {
                trainState.SetHornActive(true);
                if (onHorn != null)
                    onHorn.Raise();
            }
        }

        private void FixedUpdate()
        {
            body.MovePosition(body.position + inputVector * moveSpeed * Time.fixedDeltaTime);
        }

        public void TakeDamage(int amount)
        {
            Debug.Log("TrainDummy took " + amount + " damage.", this);
        }

        private void OnDisable()
        {
            if (trainState != null)
            {
                trainState.SetAirborne(false);
                trainState.SetHornActive(false);
                trainState.SetSpeed(0f);
                trainState.SetCurrentStation(null);
            }
        }
    }
}
