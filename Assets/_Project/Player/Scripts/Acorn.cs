using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A thrown acorn: flies to a target point in a fake arc (the sprite goes up and down,
    // the shadow stays on the ground), stops where it hits a tree or rock, and makes a noise
    // where it lands. A landed acorn can be picked up again; a snowball (L2) breaks into snow.
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public sealed class Acorn : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private Transform shadow;
        [SerializeField] private NoiseEventChannel onNoise;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip landClip;
        [SerializeField] private float arcHeight = 1.2f;
        [SerializeField] private string blockingLayer = "Obstacle";
        [SerializeField, Tooltip("Snowball: breaks when it lands")] private bool breaks;
        [SerializeField, Tooltip("Picture of the snow bits")] private Sprite puff;

        private Rigidbody2D body;
        private Collider2D hitbox;
        private Vector3 shadowScale;
        private Vector2 start;
        private Vector2 target;
        private float flightTime;
        private float elapsed;
        private float noiseRadius;
        private bool flying;
        private GameObject thrower;
        private ContactFilter2D blockingFilter;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[1];

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            hitbox.isTrigger = true;
            shadowScale = shadow != null ? shadow.localScale : Vector3.one;
            blockingFilter = new ContactFilter2D { useTriggers = false };
            blockingFilter.SetLayerMask(LayerMask.GetMask(blockingLayer));
        }

        public void Launch(Vector2 targetPoint, float time, float radius, GameObject owner)
        {
            start = body.position;
            target = targetPoint;
            flightTime = Mathf.Max(0.05f, time);
            noiseRadius = radius;
            elapsed = 0f;
            flying = true;
            thrower = owner;
        }

        private void FixedUpdate()
        {
            if (!flying)
                return;
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / flightTime);
            Vector2 next = Vector2.Lerp(start, target, t);

            // Hit a tree or rock on the way: drop right in front of it.
            if (Physics2D.Linecast(body.position, next, blockingFilter, hits) > 0)
            {
                Vector2 back = (start - target).normalized * 0.2f;
                body.MovePosition(hits[0].point + back);
                Land();
                return;
            }

            body.MovePosition(next);
            if (t >= 1f)
                Land();
        }

        private void Update()
        {
            if (!flying)
                return;
            float height = Mathf.Sin(Mathf.Clamp01(elapsed / flightTime) * Mathf.PI);
            if (visual != null)
                visual.localPosition = new Vector3(0f, height * arcHeight, 0f);
            if (shadow != null)
                shadow.localScale = shadowScale * (1f - 0.4f * height);
        }

        private void Land()
        {
            flying = false;
            if (visual != null)
                visual.localPosition = Vector3.zero;
            if (shadow != null)
                shadow.localScale = shadowScale;
            if (audioSource != null && landClip != null)
                audioSource.PlayOneShot(landClip);
            if (onNoise != null)
                onNoise.Raise(new NoiseEvent(body.position, noiseRadius, NoiseKind.AcornLand, thrower));
            if (breaks)
                Break();
        }

        private void Break()
        {
            SnowPuff.Spawn(body.position, puff, 9, 2.4f);
            hitbox.enabled = false;
            if (visual != null)
                visual.gameObject.SetActive(false);
            if (shadow != null)
                shadow.gameObject.SetActive(false);
            Destroy(gameObject, 1f); // after the landing sound
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (flying || !other.TryGetComponent(out AcornThrower collector))
                return;
            collector.AddAcorns(1);
            if (breaks)
                SnowPuff.Spawn(transform.position, puff, 5, 1.6f);
            Destroy(gameObject);
        }
    }
}
