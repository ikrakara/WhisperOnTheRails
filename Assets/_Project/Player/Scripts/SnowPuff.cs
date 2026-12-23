using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A small burst of snow: a few bits fly out, fall and fade. Used when a snowball lands
    // or when Pip picks up snow.
    public sealed class SnowPuff : MonoBehaviour
    {
        private const float Life = 0.45f;
        private const float Gravity = 5f;

        private SpriteRenderer[] bits;
        private Vector2[] speeds;
        private float age;

        public static void Spawn(Vector2 position, Sprite sprite, int count, float power)
        {
            if (sprite == null)
                return;
            var puff = new GameObject("SnowPuff").AddComponent<SnowPuff>();
            puff.transform.position = position;
            puff.Build(sprite, count, power);
        }

        private void Build(Sprite sprite, int count, float power)
        {
            bits = new SpriteRenderer[count];
            speeds = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Bit");
                go.transform.SetParent(transform, false);
                go.transform.localScale = Vector3.one * Random.Range(0.25f, 0.55f);
                bits[i] = go.AddComponent<SpriteRenderer>();
                bits[i].sprite = sprite;
                bits[i].sortingLayerName = "Overlay";
                float angle = Mathf.PI * (i + 0.5f) / count; // a fan that opens upwards
                speeds[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (power * Random.Range(0.7f, 1.2f));
            }
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life)
            {
                Destroy(gameObject);
                return;
            }
            for (int i = 0; i < bits.Length; i++)
            {
                speeds[i].y -= Gravity * Time.deltaTime;
                bits[i].transform.localPosition += (Vector3)(speeds[i] * Time.deltaTime);
                bits[i].color = new Color(1f, 1f, 1f, 1f - age / Life);
            }
        }
    }
}
