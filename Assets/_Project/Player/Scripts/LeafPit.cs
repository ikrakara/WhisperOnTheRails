using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // Some leaf piles hide a shallow pit that somebody has dug. Two sticks and a dark middle give it away.
    // When Pip steps on it the leaves fly up, he falls in, climbs out where he came from and loses a heart.
    // His paws are full of mud then: he stands there and cleans them for some seconds while the clock runs on.
    // The pit stays open for a while, and who walks into it again falls in again. When Pip has walked on, the wind
    // covers it with leaves. Hopping over it is always safe.
    [RequireComponent(typeof(LeafKick))]
    public sealed class LeafPit : MonoBehaviour
    {
        private static readonly Vector2[] Sides = { Vector2.left, Vector2.right, Vector2.down, Vector2.up };

        [SerializeField] private PipMotor pip;
        [SerializeField, Tooltip("The sticks on the leaves")] private SpriteRenderer cover;
        [SerializeField, Tooltip("The open pit")] private SpriteRenderer pit;
        [SerializeField, Tooltip("Half width and half height of the place that breaks")] private Vector2 size = new Vector2(1f, 0.55f);
        [SerializeField, Tooltip("The leaves carry him this long: a last chance to hop away")] private float crackTime = 0.12f;
        [SerializeField, Tooltip("One heart = 10")] private int damage = 10;
        [SerializeField, Min(0f), Tooltip("From the moment he falls in, no animal sees, hears or follows him for this long")]
        private float pitEscapeGraceDuration = 2.5f;
        [SerializeField] private float stayTime = 0.7f;
        [SerializeField] private float climbDistance = 1.55f;
        [SerializeField, Tooltip("After he climbed out he is safe for this long")] private float safeTime = 1.5f;
        [SerializeField, Tooltip("Seconds until the leaves cover the pit again")] private float refillTime = 6f;
        [SerializeField, Tooltip("Pip must be this far away first")] private float refillDistance = 2.6f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip thud;

        [Header("Muddy paws")]
        [SerializeField, Tooltip("Seconds he needs to clean his paws")] private float cleanTime = 5f;
        [SerializeField, Tooltip("Pip himself, to draw the mud on top of him")] private SpriteRenderer pipBody;
        [SerializeField, Tooltip("The mud on his paws")] private SpriteRenderer mud;
        [SerializeField] private Sprite mudDrop;
        [SerializeField] private AudioClip squelch;
        [SerializeField] private HudBanner banner;
        [SerializeField] private string message = "Muddy paws!";

        private float onLeaves;
        private float coverAt; // the open pit gets its leaves back after this time

        private bool IsOpen => pit.enabled;

        private void Awake()
        {
            pit.enabled = false;
            mud.enabled = false;
        }

        private void Update()
        {
            if (IsOpen && Time.time >= coverAt && Vector2.Distance(pip.transform.position, transform.position) >= refillDistance)
            {
                enabled = false;
                StartCoroutine(Cover());
                return;
            }
            if (pip.IsAirborne || pip.Locked)
            {
                onLeaves = 0f;
                return;
            }
            Vector2 way = pip.transform.position - transform.position;
            if (Mathf.Abs(way.x) >= size.x || Mathf.Abs(way.y) >= size.y)
            {
                onLeaves = 0f;
                return;
            }
            onLeaves += Time.deltaTime;
            if (onLeaves >= crackTime)
            {
                enabled = false;
                StartCoroutine(FallIn());
            }
        }

        private IEnumerator FallIn()
        {
            var look = pip.GetComponent<PipAnimator>();
            Vector2 cameFrom = -pip.Facing;
            pip.Locked = true;
            var hiding = pip.GetComponent<PipHiding>();
            hiding.FallIntoPit(pitEscapeGraceDuration);
            if (!IsOpen)
                GetComponent<LeafKick>().Burst();
            cover.enabled = false;
            pit.enabled = true;
            if (audioSource != null && thud != null)
                audioSource.PlayOneShot(thud);
            CameraFollow2D.Shake(0.15f, 0.25f);
            pip.GetComponent<PipNoise>().Emit(pip.Data.landingNoise, NoiseKind.Interact);

            Vector3 floor = transform.position + Vector3.down * 0.12f;
            Vector3 start = pip.transform.position;
            for (float t = 0f; t < 0.14f; t += Time.deltaTime)
            {
                pip.transform.position = Vector3.Lerp(start, floor, t / 0.14f);
                yield return null;
            }
            pip.transform.position = floor;
            if (look != null)
                look.Shiver(stayTime);
            yield return new WaitForSeconds(stayTime);

            Vector3 ground = FreeGround(cameFrom);
            yield return PipScene.Hop(pip.transform, look, floor, ground, 0.35f);
            if (look != null)
                look.StopPerforming();
            pip.transform.position = ground;
            yield return CleanPaws(look);
            pip.Locked = false;
            hiding.LeavePit();
            yield return null; // PipAiBridge tells the health that he is on the ground again
            yield return null;
            pip.GetComponent<TrainDurability>().TakeDamage(damage);
            yield return new WaitForSeconds(safeTime);
            coverAt = Time.time + refillTime;
            onLeaves = 0f;
            enabled = true;
        }

        private IEnumerator Cover()
        {
            float wait = GetComponent<LeafKick>().GatherAgain();
            cover.enabled = true;
            for (float t = 0f; t < wait; t += Time.deltaTime)
            {
                cover.color = new Color(1f, 1f, 1f, t / wait);
                yield return null;
            }
            cover.color = Color.white;
            pit.enabled = false;
            onLeaves = 0f;
            enabled = true;
        }

        // He shakes the mud off, bit by bit. Nobody can hurt him meanwhile, but the clock runs.
        private IEnumerator CleanPaws(PipAnimator look)
        {
            Vector3 paws = pipBody.transform.InverseTransformPoint(pip.transform.position);
            mud.sortingLayerID = pipBody.sortingLayerID;
            mud.sortingOrder = pipBody.sortingOrder + 1;
            mud.enabled = true;
            banner.Show(mudDrop, message);
            if (look != null)
                look.Shake(cleanTime);

            int shakes = Mathf.Max(1, Mathf.RoundToInt(cleanTime / PipAnimator.ShakePause));
            for (int i = 0; i < shakes; i++)
            {
                SnowPuff.Spawn(pip.transform.position + Vector3.up * 0.15f, mudDrop, 9, 2.4f);
                if (audioSource != null && squelch != null)
                    audioSource.PlayOneShot(squelch);
                mud.color = new Color(1f, 1f, 1f, 1f - 0.8f * i / shakes);
                for (float t = 0f; t < cleanTime / shakes; t += Time.deltaTime)
                {
                    // The mud sticks to him while he shakes.
                    mud.transform.SetPositionAndRotation(pipBody.transform.TransformPoint(paws), pipBody.transform.rotation);
                    yield return null;
                }
            }
            mud.enabled = false;
        }

        // Back where he came from; if a tree stands there, on another side.
        private Vector3 FreeGround(Vector2 first)
        {
            if (IsFree(first))
                return Beside(first);
            foreach (Vector2 side in Sides)
                if (IsFree(side))
                    return Beside(side);
            return Beside(first);
        }

        private Vector3 Beside(Vector2 side) =>
            transform.position + new Vector3(side.x * climbDistance, side.y * climbDistance * 0.7f, 0f);

        private bool IsFree(Vector2 side)
        {
            foreach (Collider2D other in Physics2D.OverlapCircleAll(Beside(side), 0.35f))
                if (!other.isTrigger && other.gameObject != pip.gameObject)
                    return false;
            return side != Vector2.zero;
        }
    }
}
