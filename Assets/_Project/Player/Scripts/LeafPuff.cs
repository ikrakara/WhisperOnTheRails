using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A few leaves that fly up, slow down in the air, sail back to the ground and fade (see LeafKick).
    public sealed class LeafPuff : MonoBehaviour
    {
        private const float Life = 1.3f;
        private const float FadeFrom = 0.8f;
        private const float AirDrag = 2.6f;
        private const float Gravity = 3.2f;

        private static readonly Color[] Tints =
            { Color.white, new Color(1f, 0.86f, 0.55f), new Color(1f, 0.7f, 0.6f), new Color(0.85f, 0.72f, 0.6f) };

        private SpriteRenderer[] leaves;
        private Vector2[] speeds;
        private float[] spins;
        private float age;

        public static void Spawn(Vector2 position, Sprite sprite, int count, float power, Vector2 push)
        {
            if (sprite == null || count <= 0)
                return;
            var puff = new GameObject("LeafPuff").AddComponent<LeafPuff>();
            puff.transform.position = position;
            puff.Build(sprite, count, power, push);
        }

        private void Build(Sprite sprite, int count, float power, Vector2 push)
        {
            leaves = new SpriteRenderer[count];
            speeds = new Vector2[count];
            spins = new float[count];
            float size = 0.32f / sprite.bounds.size.x; // a leaf is about a third of a cell wide
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Leaf");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.1f, 0.15f), 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                go.transform.localScale = Vector3.one * (size * Random.Range(0.75f, 1.3f));
                leaves[i] = go.AddComponent<SpriteRenderer>();
                leaves[i].sprite = sprite;
                leaves[i].sortingLayerName = "Overlay";
                leaves[i].color = Tints[Random.Range(0, Tints.Length)];
                float angle = Random.Range(0.12f, 0.88f) * Mathf.PI; // up and to the sides
                speeds[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (power * Random.Range(0.6f, 1.2f)) + push;
                spins[i] = Random.Range(-420f, 420f);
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
            float slow = Mathf.Exp(-AirDrag * Time.deltaTime);
            for (int i = 0; i < leaves.Length; i++)
            {
                speeds[i] = speeds[i] * slow + Vector2.down * (Gravity * Time.deltaTime);
                float sway = Mathf.Sin(age * 7f + i * 1.7f) * 0.5f;
                Transform leaf = leaves[i].transform;
                leaf.localPosition += new Vector3(speeds[i].x + sway, speeds[i].y, 0f) * Time.deltaTime;
                leaf.Rotate(0f, 0f, spins[i] * slow * Time.deltaTime);
                Color color = leaves[i].color;
                color.a = 1f - Mathf.InverseLerp(FadeFrom, Life, age);
                leaves[i].color = color;
            }
        }
    }
}
