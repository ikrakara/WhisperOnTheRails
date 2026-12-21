using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A thrown acorn: flies in a fake arc (the sprite goes up and down, the shadow stays on the ground),
    // bounces off trees, and makes a noise where it lands. A landed acorn can be picked up again.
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

        private Rigidbody2D body;
        private Collider2D hitbox;
        private Vector3 shadowScale;
        private float flightTime;
        private float elapsed;
        private float noiseRadius;
        private bool flying;
        private GameObject thrower;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            shadowScale = shadow != null ? shadow.localScale : Vector3.one;
            if (!flying)
                BecomePickup();
        }

        public void Launch(Vector2 direction, float distance, float time, float radius, GameObject owner)
        {
            flightTime = time;
            noiseRadius = radius;
            elapsed = 0f;
            flying = true;
            thrower = owner;
            hitbox.isTrigger = false;
            body.bodyType = RigidbodyType2D.Dynamic;
            body.linearVelocity = direction.normalized * (distance / time);
            if (owner != null && owner.TryGetComponent(out Collider2D ownerCollider))
                Physics2D.IgnoreCollision(hitbox, ownerCollider, true);
        }

        private void Update()
        {
            if (!flying)
                return;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flightTime);
            float height = Mathf.Sin(t * Mathf.PI);
            if (visual != null)
                visual.localPosition = new Vector3(0f, height * arcHeight, 0f);
            if (shadow != null)
                shadow.localScale = shadowScale * (1f - 0.4f * height);
            if (t >= 1f)
                Land();
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            // Bounce is done by the bouncy physics material; we only play a small knock.
            if (flying && audioSource != null && landClip != null)
                audioSource.PlayOneShot(landClip, 0.5f);
        }

        private void Land()
        {
            flying = false;
            if (visual != null)
                visual.localPosition = Vector3.zero;
            if (audioSource != null && landClip != null)
                audioSource.PlayOneShot(landClip);
            if (onNoise != null)
                onNoise.Raise(new NoiseEvent(transform.position, noiseRadius, NoiseKind.AcornLand, thrower));
            BecomePickup();
        }

        private void BecomePickup()
        {
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
            hitbox.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (flying || !other.TryGetComponent(out AcornThrower collector))
                return;
            collector.AddAcorns(1);
            Destroy(gameObject);
        }
    }
}
