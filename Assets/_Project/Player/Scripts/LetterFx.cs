using System.Collections;
using UnityEngine;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;
using WhisperOnTheRails.Delivery;

namespace WhisperOnTheRails.Player
{
    // Shows the invitations Pip carries as little envelopes on his back, and makes a letter
    // fly when something happens to it: to the recipient when delivered, to Hazel when she
    // steals one (with a red "!" over Pip), and back from the burrow when Pip gets it again.
    public sealed class LetterFx : MonoBehaviour
    {
        [SerializeField] private LetterBag bag;
        [SerializeField] private PipMotor motor;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite envelope;
        [SerializeField] private Sprite sparkle;
        [SerializeField] private Sprite alert;
        [SerializeField] private float envelopeWidth = 0.42f;
        [SerializeField] private Vector2 backOffset = new Vector2(-0.22f, 0.32f);
        [SerializeField] private float flyTime = 0.7f;

        private const float BagSide = 0.43f; // how far the bag hangs beside him, seen from the front or behind

        private SpriteRenderer[] carried;
        private PipAnimator look;
        private int lastCarried;
        private int lastStolen;
        private float bodyHome; // height of the body on the ground

        private void Awake()
        {
            carried = new SpriteRenderer[3];
            look = GetComponent<PipAnimator>();
            bodyHome = body != null ? body.transform.localPosition.y : 0f;
            for (int i = 0; i < carried.Length; i++)
            {
                carried[i] = MakeSprite("BackLetter_" + (i + 1), envelope, transform);
                carried[i].transform.localScale = Vector3.one * Scale(envelope, envelopeWidth);
            }
        }

        private void OnEnable()
        {
            if (bag == null)
                return;
            bag.Changed += OnChanged;
            lastCarried = bag.Carried;
            lastStolen = bag.Stolen;
        }

        private void OnDisable()
        {
            if (bag != null)
                bag.Changed -= OnChanged;
        }

        private void OnChanged()
        {
            int stolen = bag.Stolen;
            int carriedNow = bag.Carried;
            Vector3 pip = transform.position + Vector3.up * 0.4f;
            if (stolen > lastStolen)
            {
                EnemyNPC fox = NearestThief();
                Vector3 to = fox != null ? fox.transform.position + Vector3.up * 1f : pip + Vector3.right * 2f;
                StartCoroutine(Fly(pip, to, false));
                StartCoroutine(Alert());
            }
            else if (stolen < lastStolen)
            {
                Burrow burrow = Nearest<Burrow>();
                Vector3 from = burrow != null ? burrow.transform.position : pip;
                StartCoroutine(Fly(from, pip, true));
            }
            else if (carriedNow < lastCarried)
            {
                StationZone zone = Nearest<StationZone>();
                Vector3 to = zone != null ? zone.transform.position + Vector3.up * 1.2f : pip + Vector3.up * 2f;
                StartCoroutine(Fly(pip, to, true));
            }
            lastStolen = stolen;
            lastCarried = carriedNow;
        }

        private void LateUpdate()
        {
            if (bag == null || carried == null)
                return;
            int n = bag.Carried;
            float dir = look != null ? look.Turn : 1f; // turns with his body
            bool moving = motor != null && motor.Velocity.sqrMagnitude > 0.2f;
            float bob = moving ? Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.05f : 0f;
            if (body != null)
                bob += body.transform.localPosition.y - bodyHome; // the letters jump with him
            for (int i = 0; i < carried.Length; i++)
            {
                SpriteRenderer sr = carried[i];
                sr.enabled = i < n && (body == null || body.enabled);
                if (!sr.enabled)
                    continue;
                bool front = look != null && look.FacesCamera;
                bool behind = look != null && look.FacesAway;
                // They stick out of his bag: on his back from the side, at his left or right from the front and behind.
                float bagX = front ? -BagSide : behind ? BagSide : backOffset.x;
                float x = (bagX + (behind ? i : -i) * 0.05f) * dir;
                float y = backOffset.y + i * 0.09f;
                sr.transform.localPosition = new Vector3(x, y + bob, 0f);
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, (8f - i * 7f) * dir);
                if (body != null)
                {
                    sr.sortingLayerID = body.sortingLayerID;
                    sr.sortingOrder = body.sortingOrder + 1 + i;
                    sr.color = new Color(1f, 1f, 1f, body.color.a);
                }
            }
        }

        private IEnumerator Fly(Vector3 from, Vector3 to, bool sparkleAtEnd)
        {
            SpriteRenderer sr = MakeSprite("FlyingLetter", envelope, null);
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 400;
            float baseScale = Scale(envelope, envelopeWidth * 1.4f);
            float height = 1.5f + Vector3.Distance(from, to) * 0.15f;
            for (float t = 0f; t < flyTime; t += Time.deltaTime)
            {
                float k = t / flyTime;
                float e = 1f - (1f - k) * (1f - k);
                Vector3 p = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * height;
                sr.transform.position = p;
                sr.transform.localScale = Vector3.one * baseScale * (1f + Mathf.Sin(k * Mathf.PI) * 0.5f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * Mathf.PI * 2f) * 15f);
                yield return null;
            }
            Destroy(sr.gameObject);
            if (sparkleAtEnd && sparkle != null)
                yield return Burst(to);
        }

        private IEnumerator Burst(Vector3 at)
        {
            const int count = 6;
            var parts = new SpriteRenderer[count];
            for (int i = 0; i < count; i++)
            {
                parts[i] = MakeSprite("Sparkle", sparkle, null);
                parts[i].sortingLayerName = "Overlay";
                parts[i].sortingOrder = 401;
            }
            float s0 = Scale(sparkle, 0.35f);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                float k = t / 0.6f;
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2f / count;
                    parts[i].transform.position = at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (0.3f + k * 0.9f);
                    parts[i].transform.localScale = Vector3.one * s0 * (1f - k * 0.7f);
                    parts[i].color = new Color(1f, 1f, 1f, 1f - k);
                }
                yield return null;
            }
            foreach (SpriteRenderer p in parts)
                Destroy(p.gameObject);
        }

        private IEnumerator Alert()
        {
            if (alert == null)
                yield break;
            SpriteRenderer sr = MakeSprite("Alert", alert, transform);
            sr.sortingLayerName = "Overlay";
            sr.sortingOrder = 402;
            float s0 = Scale(alert, 0.45f);
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                float pop = t < 0.15f ? t / 0.15f * 1.3f : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.15f) / 0.15f));
                sr.transform.localPosition = new Vector3(0f, 1.3f + Mathf.Sin(t * 20f) * 0.04f, 0f);
                sr.transform.localScale = Vector3.one * s0 * pop;
                sr.color = new Color(1f, 1f, 1f, t > 0.9f ? 1f - (t - 0.9f) / 0.3f : 1f);
                yield return null;
            }
            Destroy(sr.gameObject);
        }

        private EnemyNPC NearestThief()
        {
            EnemyNPC best = null;
            float bestD = float.MaxValue;
            foreach (EnemyNPC e in FindObjectsByType<EnemyNPC>(FindObjectsSortMode.None))
            {
                float d = (e.transform.position - transform.position).sqrMagnitude - (e.CarryingLetter ? 1000f : 0f);
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best;
        }

        private T Nearest<T>() where T : Component
        {
            T best = null;
            float bestD = float.MaxValue;
            foreach (T c in FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                float d = (c.transform.position - transform.position).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = c;
                }
            }
            return best;
        }

        private static SpriteRenderer MakeSprite(string name, Sprite sprite, Transform parent)
        {
            var go = new GameObject(name);
            if (parent != null)
                go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            return sr;
        }

        private static float Scale(Sprite s, float width) => s != null && s.bounds.size.x > 0f ? width / s.bounds.size.x : 1f;
    }
}
