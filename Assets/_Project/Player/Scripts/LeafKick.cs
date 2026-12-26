using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A pile of dry leaves made of single leaves. Pip's paws throw up only the leaves he touches; each one flies on
    // its own way, comes down somewhere else and stays there, so the pile gets thinner with every visit.
    // Running throws them far, sneaking hardly moves them. The noise itself comes from GroundSurface.
    [RequireComponent(typeof(Collider2D))]
    public sealed class LeafKick : MonoBehaviour
    {
        private struct Leaf
        {
            public Transform body;
            public SpriteRenderer picture;
            public Vector2 home;
            public Vector2 from;
            public Vector2 to;
            public float time; // below 0 = it waits a moment before it flies
            public float length;
            public float height;
            public float spin;
            public float depth; // leaves with the same picture lie at the same depth, so they are drawn together
            public bool flying;
        }

        private const float LeafSize = 0.52f;
        private const float ForgetDistance = 4f; // Pip is far away: nothing to do

        [SerializeField, Tooltip("Only for the editor; the single leaves replace it")] private SpriteRenderer pile;
        [SerializeField] private Sprite[] leafSprites;
        [SerializeField, Range(10, 120)] private int amount = 64;
        [SerializeField, Tooltip("Half width and half height of the pile")] private Vector2 size = new Vector2(1.35f, 0.62f);
        [SerializeField, Tooltip("How near a paw has to come to a leaf")] private float touch = 0.45f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip kickClip;
        [SerializeField] private float soundPause = 0.22f;

        private Leaf[] leaves;
        private PipMotor pip;
        private float nextSound;

        private void Awake()
        {
            pile.enabled = false;
            leaves = new Leaf[amount];
            for (int i = 0; i < amount; i++)
            {
                var picture = new GameObject("Leaf").AddComponent<SpriteRenderer>();
                picture.transform.SetParent(transform, false);
                picture.sprite = leafSprites[i % leafSprites.Length];
                picture.sharedMaterial = pile.sharedMaterial;
                float angle = Random.Range(0f, 2f * Mathf.PI);
                float middle = Mathf.Pow(Random.value, 0.65f); // more leaves in the middle
                picture.transform.localPosition = new Vector3(Mathf.Cos(angle) * size.x, Mathf.Sin(angle) * size.y, 0f) * middle
                    + Vector3.back * (0.01f * (i % leafSprites.Length));
                picture.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                picture.transform.localScale = Vector3.one * (LeafSize * Random.Range(0.8f, 1.2f) / picture.sprite.bounds.size.x);
                leaves[i].picture = picture;
                leaves[i].body = picture.transform;
                leaves[i].home = picture.transform.position;
                leaves[i].depth = picture.transform.position.z;
                PutOnGround(picture);
            }
        }

        private void PutOnGround(SpriteRenderer picture)
        {
            picture.sortingLayerID = pile.sortingLayerID;
            picture.sortingOrder = pile.sortingOrder;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out PipMotor motor))
                pip = motor;
        }

        private void Update()
        {
            if (pip != null)
                KickWithPaws();
            for (int i = 0; i < leaves.Length; i++)
                if (leaves[i].flying)
                    Fly(ref leaves[i]);
        }

        private void KickWithPaws()
        {
            Vector2 paws = pip.transform.position;
            if (Vector2.Distance(paws, transform.position) > ForgetDistance)
            {
                pip = null;
                return;
            }
            if (pip.IsAirborne || pip.Velocity.sqrMagnitude < 0.25f)
                return;

            float power = pip.State == PipState.Run ? 1.5f : pip.State == PipState.Sneak ? 0.35f : 1f;
            bool any = false;
            for (int i = 0; i < leaves.Length; i++)
            {
                if (leaves[i].flying || Vector2.Distance(leaves[i].body.position, paws) > touch)
                    continue;
                Throw(ref leaves[i], paws, pip.Velocity.normalized, power);
                any = true;
            }
            if (any)
                Rustle(power);
        }

        // Every leaf goes its own way: a little away from the paws, a little along with Pip, and some luck.
        private static void Throw(ref Leaf leaf, Vector2 center, Vector2 push, float power)
        {
            leaf.from = leaf.body.position;
            Vector2 way = (leaf.from - center).normalized * 0.7f + push * 0.5f + Random.insideUnitCircle * 0.9f;
            way.y *= 0.7f; // the ground is seen from the side
            leaf.to = leaf.from + way * (power * Random.Range(0.6f, 1.4f));
            leaf.time = -Random.Range(0f, 0.1f);
            leaf.length = Random.Range(0.6f, 1.15f);
            leaf.height = power * Random.Range(0.35f, 1.1f);
            leaf.spin = Random.Range(-500f, 500f);
            leaf.flying = true;
            leaf.picture.sortingLayerName = "Overlay"; // in front of Pip while it is in the air
        }

        private void Fly(ref Leaf leaf)
        {
            leaf.time += Time.deltaTime;
            if (leaf.time <= 0f)
                return;
            float k = Mathf.Clamp01(leaf.time / leaf.length);
            float up = Mathf.Sin(Mathf.Pow(k, 0.7f) * Mathf.PI) * leaf.height; // up quickly, down slowly
            float sway = Mathf.Sin(leaf.time * 9f + leaf.spin) * 0.12f * (1f - k);
            Vector2 place = Vector2.Lerp(leaf.from, leaf.to, 1f - (1f - k) * (1f - k)) + new Vector2(sway, up);
            leaf.body.position = new Vector3(place.x, place.y, leaf.depth);
            leaf.body.Rotate(0f, 0f, leaf.spin * (1f - k) * Time.deltaTime);
            if (k < 1f)
                return;
            leaf.flying = false;
            PutOnGround(leaf.picture);
        }

        private void Rustle(float power)
        {
            if (Time.time < nextSound || audioSource == null || kickClip == null)
                return;
            nextSound = Time.time + soundPause;
            audioSource.pitch = Random.Range(0.9f, 1.12f);
            audioSource.PlayOneShot(kickClip, Mathf.Clamp01(power * 0.7f));
        }

        // The wind blows every leaf back to its place (LeafPit covers the pit again). Returns the seconds it takes.
        public float GatherAgain()
        {
            const float Longest = 1.5f;
            for (int i = 0; i < leaves.Length; i++)
            {
                leaves[i].from = leaves[i].body.position;
                leaves[i].to = leaves[i].home;
                leaves[i].time = -Random.Range(0f, 0.5f);
                leaves[i].length = Random.Range(0.6f, Longest - 0.5f);
                leaves[i].height = Random.Range(0.1f, 0.5f);
                leaves[i].spin = Random.Range(-300f, 300f);
                leaves[i].flying = true;
            }
            return Longest;
        }

        // The ground gives way under the pile (see LeafPit): all leaves fly at once.
        public void Burst()
        {
            for (int i = 0; i < leaves.Length; i++)
                Throw(ref leaves[i], transform.position, ((Vector2)(leaves[i].body.position - transform.position)).normalized, 1.5f);
            nextSound = 0f;
            Rustle(1.5f);
        }
    }
}
