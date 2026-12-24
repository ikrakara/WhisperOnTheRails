using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A raft or an ice floe that cannot carry Pip for long: it cracks and trembles as soon as he
    // stands on it, then it sinks and comes back later. He must hop on before, or in the short
    // moment after the ground is gone (coyote time in PipWater).
    [RequireComponent(typeof(SafeGround))]
    public sealed class CrackingStep : MonoBehaviour
    {
        private enum Phase { Whole, Cracking, Sinking, Gone, Rising }

        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private Sprite whole;
        [SerializeField] private Sprite cracked;
        [SerializeField, Tooltip("Seconds it still carries Pip")] private float holdTime = 0.65f;
        [SerializeField] private float sinkTime = 0.3f;
        [SerializeField, Tooltip("Seconds until it is back")] private float returnTime = 2.5f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip crackClip;

        private Collider2D area;
        private Phase phase = Phase.Whole;
        private float since;
        private Vector3 home;

        private void Awake()
        {
            area = GetComponent<Collider2D>();
            home = picture.transform.localPosition;
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (phase != Phase.Whole || !other.TryGetComponent(out PipMotor pip) || pip.IsAirborne)
                return;
            if (!area.OverlapPoint((Vector2)pip.transform.position + Vector2.up * 0.1f))
                return;
            picture.sprite = cracked;
            if (audioSource != null && crackClip != null)
                audioSource.PlayOneShot(crackClip);
            Go(Phase.Cracking);
        }

        private void Update()
        {
            if (phase == Phase.Whole)
                return;
            since += Time.deltaTime;
            switch (phase)
            {
                case Phase.Cracking:
                    picture.transform.localPosition = home + new Vector3(Mathf.Sin(Time.time * 75f) * 0.035f, 0f, 0f);
                    if (since >= holdTime)
                    {
                        area.enabled = false; // nothing under his paws any more
                        Go(Phase.Sinking);
                    }
                    break;
                case Phase.Sinking:
                    Draw(1f - since / sinkTime);
                    if (since >= sinkTime)
                        Go(Phase.Gone);
                    break;
                case Phase.Gone:
                    if (since >= returnTime)
                    {
                        picture.sprite = whole;
                        Go(Phase.Rising);
                    }
                    break;
                case Phase.Rising:
                    Draw(since / sinkTime);
                    if (since >= sinkTime)
                    {
                        Draw(1f);
                        area.enabled = true;
                        Go(Phase.Whole);
                    }
                    break;
            }
        }

        // 1 = floats on the water, 0 = under it.
        private void Draw(float height)
        {
            height = Mathf.Clamp01(height);
            picture.color = new Color(1f, 1f, 1f, height);
            picture.transform.localPosition = home + Vector3.down * (0.2f * (1f - height));
            picture.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, height);
        }

        private void Go(Phase next)
        {
            phase = next;
            since = 0f;
        }
    }
}
