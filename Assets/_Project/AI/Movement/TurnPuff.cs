using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.AI
{
    // The little cloud under the paws when an animal or Pip lands after a turn: dust in the woods, bits of snow
    // in the snow level (the level with ice). Only a look: nobody hears or sees it. The clouds are used again.
    public sealed class TurnPuff : MonoBehaviour
    {
        private const int Bits = 8;
        private const float Life = 0.45f;
        private const float SnowGravity = 5.5f;
        private const string DustName = "turn_dust";
        private const string SnowName = "turn_snow";

        private static readonly Stack<TurnPuff> Free = new Stack<TurnPuff>();
        private static Sprite dust;
        private static Sprite snow;
        private static int knownScene = -1;
        private static bool inSnow;

        private readonly SpriteRenderer[] bits = new SpriteRenderer[Bits];
        private readonly Vector2[] speeds = new Vector2[Bits];
        private readonly float[] sizes = new float[Bits];
        private float age;
        private bool isSnow;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget()
        {
            Free.Clear();
            knownScene = -1;
        }

        public static void Spawn(Vector2 paws, SpriteRenderer body)
        {
            int scene = body.gameObject.scene.handle;
            if (scene != knownScene)
            {
                knownScene = scene;
                Free.Clear(); // the old ones went away with their level
                inSnow = FindAnyObjectByType<IceZone>() != null;
                dust = Resources.Load<Sprite>(DustName);
                snow = Resources.Load<Sprite>(SnowName);
            }
            TurnPuff puff = Free.Count > 0 ? Free.Pop() : new GameObject("TurnPuff").AddComponent<TurnPuff>();
            puff.Begin(paws, body);
        }

        private void Awake()
        {
            for (int i = 0; i < Bits; i++)
            {
                bits[i] = new GameObject("Bit").AddComponent<SpriteRenderer>();
                bits[i].transform.SetParent(transform, false);
            }
        }

        private void Begin(Vector2 paws, SpriteRenderer body)
        {
            transform.position = paws;
            age = 0f;
            isSnow = inSnow;
            for (int i = 0; i < Bits; i++)
            {
                float way = i % 2 == 0 ? 1f : -1f;
                bits[i].sprite = isSnow ? snow : dust;
                bits[i].sortingLayerID = body.sortingLayerID;
                bits[i].sortingOrder = body.sortingOrder + 1;
                bits[i].transform.localPosition = new Vector3(way * Random.Range(0.08f, 0.36f), Random.Range(0f, 0.08f), 0f);
                sizes[i] = Random.Range(0.8f, 1.3f);
                speeds[i] = isSnow
                    ? new Vector2(way * Random.Range(0.3f, 1.3f), Random.Range(0.9f, 1.6f))
                    : new Vector2(way * Random.Range(0.2f, 0.8f), Random.Range(0.25f, 0.5f));
            }
            gameObject.SetActive(true);
            Show();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= Life)
            {
                gameObject.SetActive(false);
                Free.Push(this);
                return;
            }
            for (int i = 0; i < Bits; i++)
            {
                if (isSnow)
                    speeds[i].y -= SnowGravity * Time.deltaTime;
                bits[i].transform.localPosition += (Vector3)(speeds[i] * Time.deltaTime);
            }
            Show();
        }

        // Snow stays small and falls down again; dust spreads and gets thin.
        private void Show()
        {
            float k = age / Life;
            var colour = new Color(1f, 1f, 1f, isSnow ? 1f - k * k * k : 0.9f * (1f - k));
            for (int i = 0; i < Bits; i++)
            {
                bits[i].color = colour;
                bits[i].transform.localScale = Vector3.one * sizes[i] * (isSnow ? 1f : 0.5f + 1.1f * k);
            }
        }
    }
}
