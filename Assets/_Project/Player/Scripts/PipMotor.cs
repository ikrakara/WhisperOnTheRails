using System;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Moves Pip with a Rigidbody2D: acceleration curve, run/sneak speeds,
    // a buffered hop and a bounce-back when he hits something hard.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(PipInput))]
    public sealed class PipMotor : MonoBehaviour
    {
        private const float SlideAroundSpeed = 2.4f;

        [SerializeField] private PipData data;
        [SerializeField] private PipWater water;
        [SerializeField, Tooltip("Ice and deep snow (optional)")] private PipTerrain terrain;

        [SerializeField, Tooltip("Pip never leaves this part of the world, however fast he is")] private Rect bounds = Rect.MinMaxRect(-27.75f, -17.35f, 27.75f, 18f);

        private Rigidbody2D body;
        private PipInput input;
        private float bumpEndsAt;
        private float hopBufferedUntil = -1f;
        private float airborneUntil;
        private float nextHopAt;
        private bool wasAirborne;
        private float whisperUntil;
        private bool locked;

        // True while something else moves Pip, for example when he fell into the water.
        // Nobody can push him around meanwhile.
        public bool Locked
        {
            get => locked;
            set
            {
                locked = value;
                body.constraints = value ? RigidbodyConstraints2D.FreezeAll : RigidbodyConstraints2D.FreezeRotation;
            }
        }

        public PipData Data => data;
        public PipState State { get; private set; } = PipState.Idle;
        public Vector2 Facing { get; private set; } = Vector2.right;
        public Vector2 Velocity => body.linearVelocity;
        public bool IsStunned => State == PipState.Bump;
        public bool IsAirborne => Time.time < airborneUntil;
        // 0..1 progress of the current hop, 0 on the ground.
        public float HopProgress => IsAirborne ? 1f - (airborneUntil - Time.time) / data.hopDuration : 0f;

        public event Action<PipState> StateChanged;
        public event Action Hopped;
        public event Action Landed;
        public event Action<Vector2, float> Bumped; // contact point, hit speed

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            input = GetComponent<PipInput>();
        }

        private void Update()
        {
            // Input is read in Update (every frame), physics happens in FixedUpdate.
            if (input.HopPressed)
                hopBufferedUntil = Time.time + data.hopBufferTime; // jump buffering
            if (wasAirborne && !IsAirborne)
            {
                wasAirborne = false;
                Landed?.Invoke();
            }

            if (input.Move.sqrMagnitude > 0.01f && State != PipState.Bump)
                Facing = input.Move.normalized;
        }

        private void FixedUpdate()
        {
            float now = Time.time;
            float dt = Time.fixedDeltaTime;

            if (Locked)
            {
                body.linearVelocity = Vector2.zero;
                hopBufferedUntil = -1f;
                SetState(PipState.Idle);
                return;
            }

            KeepInside();

            if (State == PipState.Bump)
            {
                // Let the bounce slow down, no control until the stun ends.
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, data.runSpeed / data.bumpStunTime * dt);
                if (now < bumpEndsAt)
                    return;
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

            Vector2 move = input.Move;
            bool moving = move.sqrMagnitude > 0.01f;
            PipState target;
            float maxSpeed;
            if (!moving)
            {
                target = now < whisperUntil ? PipState.Whisper : PipState.Idle;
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

        // The walls stop him; this is the safety net for a push, a hop out of a pit or a slide on ice.
        private void KeepInside()
        {
            Vector2 now = body.position;
            Vector2 inside = Vector2.Max(bounds.min, Vector2.Min(bounds.max, now));
            if (now == inside)
                return;
            body.position = inside;
            Vector2 speed = body.linearVelocity;
            if (now.x != inside.x)
                speed.x = 0f;
            if (now.y != inside.y)
                speed.y = 0f;
            body.linearVelocity = speed;
        }

        // Standing still, Pip shows his whisper pose for a moment.
        public void WhisperFor(float seconds) => whisperUntil = Time.time + seconds;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.contactCount == 0)
                return;
            // Pushable things (logs, crates) have a dynamic body: Pip pushes them, no bounce.
            if (collision.rigidbody != null && collision.rigidbody.bodyType == RigidbodyType2D.Dynamic)
                return;

            // Animals are soft: Pip stops in front of them, but he does not bounce or get hurt.
            if (IsAnimal(collision))
                return;

            float hitSpeed = collision.relativeVelocity.magnitude;
            if (hitSpeed < data.bumpMinSpeed)
                return;

            ContactPoint2D contact = collision.GetContact(0);
            Bump(contact.normal * hitSpeed * data.bumpBounce, contact.point, hitSpeed);
        }

        private static bool IsAnimal(Collision2D collision) => collision.gameObject.layer == LayerMask.NameToLayer("NPC");

        // Pip walks around an animal that stands in his way instead of pushing against him.
        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!IsAnimal(collision) || collision.contactCount == 0 || State == PipState.Bump || Locked)
                return;
            Vector2 away = collision.GetContact(0).normal;
            Vector2 wish = input.Move.normalized;
            if (Vector2.Dot(wish, away) > -0.3f)
                return;
            Vector2 side = new Vector2(-away.y, away.x);
            if (Vector2.Dot(wish, side) < 0f)
                side = -side;
            body.linearVelocity += side * (SlideAroundSpeed - Vector2.Dot(body.linearVelocity, side));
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
