using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Tracks the ice and snow areas Pip stands in. PipMotor reads Grip (how fast he can speed up and
    // turn), BrakeGrip (how fast he can slow down: very low on ice, so he slides far) and SpeedMultiplier
    // (deep snow and bushes slow him, ice shoots him forward). PipAnimator reads IsSliding to glide instead of walking. The brook is narrow, so the slide goes on for
    // a moment after Pip leaves the ice or hops on it.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipTerrain : MonoBehaviour
    {
        [SerializeField, Range(0.02f, 1f)] private float iceGrip = 0.12f;
        [SerializeField, Range(0.02f, 1f), Tooltip("Lower = longer slide after the keys are released")] private float iceBrakeGrip = 0.035f;
        [SerializeField, Range(1f, 2f), Tooltip("Pip picks up speed on ice")] private float iceSpeed = 1.6f;
        [SerializeField, Range(0.02f, 1f), Tooltip("How hard the ice pushes Pip the way he already goes")] private float icePush = 0.5f;
        [SerializeField, Tooltip("Pip never slides faster than this")] private float iceTopSpeed = 7f;
        [SerializeField, Range(0f, 2f), Tooltip("Seconds the slide goes on after leaving the ice")] private float slideCarry = 1f;

        [SerializeField, Range(0.3f, 1f), Tooltip("Walking and running speed next to the road: a bit slower in the grass, slower in the snow")] private float groundSpeed = 1f;
        [SerializeField, Tooltip("On this road he has his full speed (none in the snow level: it snowed on the road too)")] private RoadMap road;
        [SerializeField, Range(0.3f, 1f), Tooltip("Twigs slow him down a little in a bush")] private float bushSpeed = 0.8f;

        private const float steerGrip = 0.4f;
        private const float gentleBrakeGrip = 0.3f;

        private PipMotor motor;
        private PipWater water;
        private PipHiding hiding;
        private int iceCount;
        private int gentleCount;
        private float leftIceAt = float.NegativeInfinity;
        private readonly System.Collections.Generic.List<SlowZone> slow = new System.Collections.Generic.List<SlowZone>();

        // Snow lies on the floes and the island in the lake: he does not slip there.
        private bool OnSnow => water != null && water.OnStep;
        public bool OnIce => iceCount > 0 && !motor.IsAirborne && !OnSnow;
        public float IceTopSpeed => OnIce ? iceTopSpeed : float.PositiveInfinity;
        private bool Slippery => !OnSnow && (iceCount > 0 || Time.time - leftIceAt < slideCarry);
        public bool IsSliding => Slippery && !motor.IsAirborne && motor.Velocity.sqrMagnitude > 1f;

        // Going on in the same direction: the ice pushes. Turning: very little grip.
        public float Grip(Vector2 velocity, Vector2 wanted)
        {
            if (!OnIce)
                return 1f;
            return SameWay(velocity, wanted) ? icePush : iceGrip;
        }

        public float BrakeGrip(Vector2 velocity, Vector2 wanted)
        {
            if (!Slippery)
                return gentleCount > 0 && !OnSnow ? gentleBrakeGrip : 1f;
            // Off the ice he may steer away again; without a key or straight on he keeps sliding.
            bool steering = wanted.sqrMagnitude > 0.01f && !SameWay(velocity, wanted);
            return iceCount == 0 && steering ? steerGrip : iceBrakeGrip;
        }

        private static bool SameWay(Vector2 a, Vector2 b) => Vector2.Dot(a.normalized, b.normalized) > 0.7f;

        public float SpeedMultiplier
        {
            get
            {
                float ground = motor.State == PipState.Sneak || (road != null && road.Contains(transform.position)) ? 1f : groundSpeed; // sneaking is slow enough already
                float m = OnIce ? iceSpeed : ground;
                if (hiding != null && hiding.InBush)
                    m = Mathf.Min(m, bushSpeed);
                foreach (SlowZone z in slow)
                    if (z != null)
                        m = Mathf.Min(m, z.SpeedMultiplier);
                return motor.IsAirborne ? 1f : m;
            }
        }

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            water = GetComponent<PipWater>();
            hiding = GetComponent<PipHiding>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out IceZone ice))
            {
                if (ice.Gentle) gentleCount++;
                else iceCount++;
            }
            if (other.TryGetComponent(out SlowZone z) && !slow.Contains(z)) slow.Add(z);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out IceZone ice))
            {
                if (ice.Gentle)
                {
                    gentleCount = Mathf.Max(0, gentleCount - 1);
                }
                else
                {
                    iceCount = Mathf.Max(0, iceCount - 1);
                    leftIceAt = Time.time;
                }
            }
            if (other.TryGetComponent(out SlowZone z)) slow.Remove(z);
        }
    }
}
