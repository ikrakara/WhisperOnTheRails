using System;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Moves Pip with a Rigidbody2D: acceleration curve, run/sneak speeds,
    // buffered dash and a bounce-back when he hits something hard.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PipInput))]
    public sealed class PipMotor : MonoBehaviour
    {
        [SerializeField] private PipData data;
        [SerializeField] private PipWater water;
        [SerializeField, Tooltip("Ice and deep snow (optional)")] private PipTerrain terrain;

        private Rigidbody2D body;
        private PipInput input;
        private float dashBufferedUntil = -1f;
        private float dashEndsAt;
        private float nextDashAt;
        private float bumpEndsAt;
        private Vector2 dashDirection;
        private float hopBufferedUntil = -1f;
        private float airborneUntil;
        private float nextHopAt;
        private bool wasAirborne;

        public PipData Data => data;
        public PipState State { get; private set; } = PipState.Idle;
        public Vector2 Facing { get; private set; } = Vector2.right;
        public Vector2 Velocity => body.linearVelocity;
        public bool IsStunned => State == PipState.Bump;
        public bool IsAirborne => Time.time < airborneUntil;
        // 0..1 progress of the current hop, 0 on the ground.
        public float HopProgress => IsAirborne ? 1f - (airborneUntil - Time.time) / data.hopDuration : 0f;

        public event Action<PipState> StateChanged;
        public event Action Dashed;
        public event Action Hopped;
        public event Action Landed;
        public event Action<Vector2, float> Bumped; // contact point, hit speed

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            input = GetComponent<PipInput>();
        }

        private void Update()
        {
            // Input is read in Update (every frame), physics happens in FixedUpdate.
            if (input.DashPressed)
                dashBufferedUntil = Time.time + data.dashBufferTime;
            if (input.HopPressed)
                hopBufferedUntil = Time.time + data.hopBufferTime; // jump buffering
            if (wasAirborne && !IsAirborne)
            {
                wasAirborne = false;
                Landed?.Invoke();
            }

            if (input.Move.sqrMagnitude > 0.01f && State != PipState.Dash && State != PipState.Bump)
                Facing = input.Move.normalized;
        }

        private void FixedUpdate()
        {
            float now = Time.time;
            float dt = Time.fixedDeltaTime;

            if (State == PipState.Bump)
            {
                // Let the bounce slow down, no control until the stun ends.
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, data.runSpeed / data.bumpStunTime * dt);
                if (now < bumpEndsAt)
                    return;
                SetState(PipState.Idle);
            }

            if (State == PipState.Dash)
            {
                if (now < dashEndsAt)
                {
                    body.linearVelocity = dashDirection * data.dashSpeed;
                    return;
                }
                body.linearVelocity = dashDirection * data.runSpeed;
                SetState(PipState.Idle);
            }

            // Hop: allowed on solid ground, or within coyote time after leaving it.
            bool groundOk = water == null || water.CanTakeOff;
            if (hopBufferedUntil >= now && !IsAirborne && now >= nextHopAt && groundOk && State != PipState.Bump)
            {
                airborneUntil = now + data.hopDuration;
                nextHopAt = airborneUntil + data.hopCooldown;
                hopBufferedUntil = -1f;
                wasAirborne = true;
                Hopped?.Invoke();
            }

            if (dashBufferedUntil >= now && now >= nextDashAt)
            {
                StartDash(now);
                return;
            }

            Vector2 move = input.Move;
            bool moving = move.sqrMagnitude > 0.01f;
            PipState target;
            float maxSpeed;
            if (!moving)
            {
                target = input.WhisperHeld ? PipState.Whisper : PipState.Idle;
                maxSpeed = 0f;
            }
            else if (input.SneakHeld)
            {
                target = PipState.Sneak;
                maxSpeed = data.sneakSpeed;
            }
            else if (input.RunHeld)
            {
                target = PipState.Run;
                maxSpeed = data.runSpeed;
            }
            else
            {
                target = PipState.Walk;
                maxSpeed = data.walkSpeed;
            }

            if (water != null)
                maxSpeed *= water.SpeedMultiplier;
            if (terrain != null)
                maxSpeed = Mathf.Min(maxSpeed * terrain.SpeedMultiplier, terrain.IceTopSpeed);
            Vector2 desired = move * maxSpeed;
            Vector2 current = body.linearVelocity;
            float rate;
            if (desired.sqrMagnitude >= current.sqrMagnitude)
            {
                // Speeding up: the curve makes the first moment softer.
                float fraction = current.magnitude / data.runSpeed;
                rate = data.runSpeed / data.accelerationTime * data.accelerationCurve.Evaluate(fraction);
                if (terrain != null)
                    rate *= terrain.Grip(current, desired); // ice pushes him on, but he turns slowly
            }
            else
            {
                rate = data.runSpeed / data.decelerationTime;
                if (terrain != null)
                    rate *= terrain.BrakeGrip(current, desired); // on ice Pip hardly brakes: he keeps sliding
            }
            body.linearVelocity = Vector2.MoveTowards(current, desired, rate * dt);
            SetState(target);
        }

        private void StartDash(float now)
        {
            dashDirection = input.Move.sqrMagnitude > 0.01f ? input.Move.normalized : Facing;
            Facing = dashDirection;
            dashEndsAt = now + data.dashDuration;
            nextDashAt = dashEndsAt + data.dashCooldown;
            dashBufferedUntil = -1f;
            body.linearVelocity = dashDirection * data.dashSpeed;
            SetState(PipState.Dash);
            Dashed?.Invoke();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.contactCount == 0)
                return;
            // Pushable things (logs, crates) have a dynamic body: Pip pushes them, no bounce.
            if (collision.rigidbody != null && collision.rigidbody.bodyType == RigidbodyType2D.Dynamic)
                return;

            float hitSpeed = collision.relativeVelocity.magnitude;
            if (hitSpeed < data.bumpMinSpeed)
                return;

            ContactPoint2D contact = collision.GetContact(0);
            Bump(contact.normal * hitSpeed * data.bumpBounce, contact.point, hitSpeed);
        }

        // Also used by enemies (for example a bite) to push Pip back.
        public void Bump(Vector2 pushVelocity, Vector2 point, float strength)
        {
            body.linearVelocity = pushVelocity;
            bumpEndsAt = Time.time + data.bumpStunTime;
            SetState(PipState.Bump);
            Bumped?.Invoke(point, strength);
        }

        private void SetState(PipState state)
        {
            if (State == state)
                return;
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
