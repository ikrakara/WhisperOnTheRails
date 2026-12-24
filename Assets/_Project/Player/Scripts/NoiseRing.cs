using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace WhisperOnTheRails.Player
{
    // One "sound is light" ring: grows to the noise radius and fades out,
    // with a 2D light that lights the forest for a moment.
    public sealed class NoiseRing : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private Light2D glow;
        [SerializeField] private float baseDuration = 0.6f;
        [SerializeField] private float durationPerUnit = 0.08f;
        [SerializeField] private float peakIntensity = 1.2f;
        [Tooltip("Diameter of the ring sprite in world units at scale 1 (128 px / 32 PPU = 4).")]
        [SerializeField] private float spriteDiameter = 4f;

        private float elapsed;
        private float duration;
        private float radius;
        private float light = 1f;
        private Color color;

        public void Play(Vector2 position, float noiseRadius, Color tint, float lightScale, bool showRing)
        {
            transform.position = position;
            radius = noiseRadius;
            color = tint;
            light = lightScale;
            ring.enabled = showRing;
            duration = baseDuration + durationPerUnit * noiseRadius;
            elapsed = 0f;
            gameObject.SetActive(true);
            Apply(0f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (t >= 1f)
            {
                gameObject.SetActive(false);
                return;
            }
            Apply(t);
        }

        private void Apply(float t)
        {
            float grow = 1f - Mathf.Pow(1f - t, 3f); // fast start, slow end
            float r = Mathf.Max(0.05f, radius * grow);
            float scale = r * 2f / spriteDiameter;
            ring.transform.localScale = new Vector3(scale, scale, 1f);

            Color c = color;
            c.a = color.a * (1f - t);
            ring.color = c;

            glow.color = color;
            glow.pointLightOuterRadius = r;
            glow.pointLightInnerRadius = r * 0.4f;
            glow.intensity = light * peakIntensity * (1f - t) * (1f - t);
        }
    }
}
