using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // Deep water. Pip can only cross it on stones, rafts and ice floes, and the gaps between them must
    // be hopped. When the ground is gone (he walked off a stone, or a floe sank under him) he may still
    // hop for a very short moment: coyote time, see CanTakeOff. After that he falls in with a loud
    // splash, jumps out where he last stood on firm ground and loses a heart.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipWater : MonoBehaviour
    {
        private const float StepEdge = 0.15f; // a paw may stick out this far over the edge of a stone
        private const float LandingHelp = 0.42f; // a hop that just misses a stone or the shore still ends on it
        private const float HelpSpeed = 9f;
        private const float ShoreEdge = 0.4f; // he climbs out at least this far from the water

        private static readonly Vector2[] Sides = { Vector2.right, Vector2.left, Vector2.down, Vector2.up };

        [SerializeField] private float splashNoise = 7f;
        [SerializeField, Tooltip("Seconds until Pip has climbed out again")] private float climbTime = 1.1f;
        [SerializeField, Tooltip("One heart = 10")] private int fallDamage = 10;
        [SerializeField] private float shiverTime = 0.7f;
        [SerializeField] private float jumpOutTime = 0.45f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip splashClip;
        [SerializeField] private ParticleSystem splash;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer shadow;

        private readonly List<Collider2D> waters = new List<Collider2D>();
        private readonly List<Collider2D> steps = new List<Collider2D>();
        private PipMotor motor;
        private PipNoise noise;
        private PipAnimator look;
        private TrainDurability health;
        private float lastGroundedTime;
        private Vector3 firmGround;
        private bool inTheAir;
        private Vector2 help; // the rest of the way onto the stone after a hop that was a bit short

        private Vector2 Feet => (Vector2)transform.position + Vector2.up * 0.1f;
        public bool IsFalling { get; private set; }
        public bool OnStep => Near(steps, StepEdge) != null;
        public bool OverWater => Near(waters, 0f) != null && !OnStep;
        public bool CanTakeOff => !IsFalling && (!OverWater || Time.time - lastGroundedTime <= motor.Data.coyoteTime);

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            noise = GetComponent<PipNoise>();
            look = GetComponent<PipAnimator>();
            health = GetComponent<TrainDurability>();
            firmGround = transform.position;
        }

        private void HelpLanding()
        {
            if (!OverWater)
                return;
            Collider2D step = null;
            float best = LandingHelp;
            foreach (SafeGround ground in SafeGround.All)
            {
                if (!ground.Area.enabled) // a floe that has just sunk
                    continue;
                float distance = Vector2.Distance(ground.Area.ClosestPoint(Feet), Feet);
                if (distance >= best)
                    continue;
                step = ground.Area;
                best = distance;
            }
            if (step == null)
            {
                ReachShore();
                return;
            }
            Vector2 edge = step.ClosestPoint(Feet);
            Vector2 inside = Vector2.MoveTowards(edge, step.bounds.center, 0.1f);
            help = inside - Feet;
        }

        // The same help for a hop that ends just before the shore.
        private void ReachShore()
        {
            for (float way = 0.1f; way <= LandingHelp; way += 0.1f)
            {
                foreach (Vector2 side in Sides)
                {
                    Vector2 point = Feet + side * way;
                    if (waters.Exists(water => water != null && water.OverlapPoint(point)))
                        continue;
                    help = side * way;
                    return;
                }
            }
        }

        private void Update()
        {
            if (IsFalling)
                return;
            if (motor.IsAirborne)
            {
                inTheAir = true;
                return;
            }
            if (inTheAir)
            {
                inTheAir = false;
                HelpLanding(); // before he can fall in
            }
            if (help != Vector2.zero)
            {
                Vector2 step = Vector2.ClampMagnitude(help, HelpSpeed * Time.deltaTime);
                help -= step;
                transform.position += (Vector3)step;
                lastGroundedTime = Time.time;
                return;
            }
            if (!OverWater)
            {
                lastGroundedTime = Time.time;
                RememberFirmGround();
            }
            else if (Time.time - lastGroundedTime > motor.Data.coyoteTime)
            {
                StartCoroutine(FallIn());
            }
        }

        // The shore, or the middle of a stone that does not sink.
        private void RememberFirmGround()
        {
            Collider2D step = Near(steps, StepEdge);
            if (step != null)
            {
                if (step.GetComponent<CrackingStep>() == null)
                    firmGround = step.bounds.center - Vector3.up * 0.1f;
            }
            else if (Near(waters, ShoreEdge) == null)
            {
                firmGround = transform.position;
            }
        }

        private IEnumerator FallIn()
        {
            IsFalling = true;
            motor.Locked = true;
            if (splash != null)
            {
                splash.transform.position = transform.position;
                splash.Emit(16);
            }
            if (audioSource != null && splashClip != null)
                audioSource.PlayOneShot(splashClip);
            CameraFollow2D.Shake(0.1f, 0.2f);
            if (noise != null)
                noise.Emit(splashNoise, NoiseKind.Run);
            Show(false);

            yield return new WaitForSeconds(climbTime);
            // He jumps out of the water onto the firm ground.
            Vector3 surface = transform.position;
            if (splash != null)
                splash.Emit(10);
            Show(true);
            yield return PipScene.Hop(transform, look, surface, firmGround, jumpOutTime);
            if (look != null)
                look.StopPerforming();
            transform.position = firmGround;
            motor.Locked = false;
            yield return null; // PipAiBridge tells the health that he is on the ground again
            yield return null;
            if (health != null)
                health.TakeDamage(fallDamage); // while IsFalling is on, PipHurt does not knock him back into the water

            // Cold and wet: he shivers for a moment, so a key that is still held does not send him straight back in.
            motor.Locked = true;
            if (look != null)
                look.Shiver(shiverTime);
            yield return new WaitForSeconds(shiverTime);
            motor.Locked = false;
            lastGroundedTime = Time.time;
            IsFalling = false;
        }

        private void Show(bool visible)
        {
            if (body != null)
                body.enabled = visible;
            if (shadow != null)
                shadow.enabled = visible;
        }

        private Collider2D Near(List<Collider2D> areas, float distance)
        {
            foreach (Collider2D area in areas)
            {
                if (area == null || !area.enabled)
                    continue;
                if (area.OverlapPoint(Feet) ||
                    (distance > 0f && Vector2.Distance(area.ClosestPoint(Feet), Feet) <= distance))
                    return area;
            }
            return null;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<WaterZone>() != null && !waters.Contains(other)) waters.Add(other);
            if (other.GetComponent<SafeGround>() != null && !steps.Contains(other)) steps.Add(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            waters.Remove(other);
            steps.Remove(other);
        }
    }
}
