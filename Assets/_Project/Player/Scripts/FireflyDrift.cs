using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Small idle motion for fireflies: a slow wandering circle and a soft blink.
    public sealed class FireflyDrift : MonoBehaviour
    {
        [SerializeField] private float radius = 0.35f;
        [SerializeField] private float speed = 0.7f;
        [SerializeField] private UnityEngine.Rendering.Universal.Light2D glow;

        private Vector3 home;
        private float phase;
        private float baseIntensity;

        private void Awake()
        {
            home = transform.position;
            phase = Random.value * 10f;
            if (glow != null)
                baseIntensity = glow.intensity;
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            transform.position = home + new Vector3(Mathf.Sin(t) * radius, Mathf.Sin(t * 1.7f) * radius * 0.6f, 0f);
            if (glow != null)
                glow.intensity = baseIntensity * (0.6f + 0.4f * Mathf.Sin(t * 3.1f));
        }
    }
}
