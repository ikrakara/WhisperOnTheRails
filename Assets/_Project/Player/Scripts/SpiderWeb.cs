using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A web between two trees. From far away it is hard to see: only the spider and a few leaves hang in the air.
    // Pip gets stuck in it when he walks, runs or hops through. He struggles, and every shake makes noise that
    // the fox can hear. Then the web tears and the way is free. It takes no heart.
    // Sneaking is slow, but he slips through without touching a thread.
    public sealed class SpiderWeb : MonoBehaviour
    {
        [SerializeField] private PipMotor pip;
        [SerializeField] private SpriteRenderer web;
        [SerializeField] private Sprite tornWeb;
        [SerializeField] private SpriteRenderer spider;
        [SerializeField, Tooltip("Where the spider runs when the web tears")] private Vector2 spiderShelter;
        [SerializeField, Tooltip("Half width and half depth of the place where he gets stuck")] private Vector2 size = new Vector2(0.9f, 0.2f);
        [SerializeField, Tooltip("Seconds")] private float stuckTime = 2f;
        [SerializeField, Tooltip("How far away his struggle is heard")] private float struggleNoise = 14f;

        [Header("How well one can see it")]
        [SerializeField, Range(0f, 1f)] private float faint = 0.3f;
        [SerializeField, Tooltip("From here on the threads begin to shine")] private float shineDistance = 3.2f;

        [Header("Effects")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip rustle;
        [SerializeField] private Sprite leaf;
        [SerializeField] private HudBanner banner;
        [SerializeField] private string message = "Caught in a web!";

        private Vector3 webPlace;
        private Vector3 spiderPlace;

        private void Awake()
        {
            webPlace = web.transform.localPosition;
            spiderPlace = spider.transform.localPosition;
            Shine(faint);
        }

        private void Update()
        {
            Vector2 way = transform.InverseTransformPoint(pip.transform.position);
            float near = Mathf.InverseLerp(shineDistance, 1f, way.magnitude);
            Shine(Mathf.Lerp(faint, 0.85f, near));
            // The spider sways a little on its thread.
            spider.transform.localPosition = spiderPlace + Vector3.up * (Mathf.Sin(Time.time * 1.7f) * 0.012f);

            bool inWeb = Mathf.Abs(way.x) < size.x && Mathf.Abs(way.y) < size.y;
            bool careful = !pip.IsAirborne && (pip.State == PipState.Sneak || pip.State == PipState.Idle);
            if (inWeb && !careful && !pip.Locked)
            {
                enabled = false;
                StartCoroutine(Stick());
            }
        }

        private IEnumerator Stick()
        {
            var look = pip.GetComponent<PipAnimator>();
            var noise = pip.GetComponent<PipNoise>();
            pip.Locked = true;
            Shine(0.9f);
            banner.Show(spider.sprite, message);
            CameraFollow2D.Shake(0.08f, 0.15f);
            look.Shake(stuckTime);

            // The threads lie over him while he struggles.
            int order = web.sortingOrder;
            web.sortingLayerID = look.Body.sortingLayerID;
            float nextStruggle = 0f;
            for (float t = 0f; t < stuckTime; t += Time.deltaTime)
            {
                web.sortingOrder = look.Body.sortingOrder + 2;
                spider.sortingOrder = web.sortingOrder + 1;
                if (t >= nextStruggle)
                {
                    nextStruggle += PipAnimator.ShakePause;
                    noise.Emit(struggleNoise, NoiseKind.Interact);
                    if (audioSource != null && rustle != null)
                        audioSource.PlayOneShot(rustle, 0.7f);
                }
                float pull = Mathf.Exp(-Mathf.Repeat(t, PipAnimator.ShakePause) * 6f);
                Vector3 swing = new Vector3(Mathf.Sin(t * 55f), Mathf.Cos(t * 47f) * 0.6f, 0f) * (0.05f * pull);
                web.transform.localPosition = webPlace + swing;
                spider.transform.localPosition = spiderPlace + swing;
                yield return null;
            }

            Tear(order);
            pip.Locked = false;
            yield return RunAway();
        }

        private void Tear(int order)
        {
            web.sprite = tornWeb;
            web.transform.localPosition = webPlace;
            web.sortingOrder = order;
            spider.sortingOrder = order + 1;
            Shine(0.5f);
            SnowPuff.Spawn(web.transform.position, leaf, 4, 1.8f);
            if (audioSource != null && rustle != null)
                audioSource.PlayOneShot(rustle);
        }

        // The spider climbs up to the branches.
        private IEnumerator RunAway()
        {
            Vector3 from = spider.transform.localPosition;
            Vector3 to = spiderShelter;
            Vector2 path = to - from;
            Quaternion turn = Quaternion.FromToRotation(Vector3.up, path);
            float seconds = path.magnitude / 1.1f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                spider.transform.localRotation = Quaternion.Slerp(spider.transform.localRotation, turn, Time.deltaTime * 10f);
                Vector3 step = Vector3.Cross(path.normalized, Vector3.forward) * (Mathf.Sin(t * 30f) * 0.012f);
                spider.transform.localPosition = Vector3.Lerp(from, to, t / seconds) + step;
                yield return null;
            }
            spider.transform.localPosition = to;
        }

        private void Shine(float strength)
        {
            Color color = web.color;
            color.a = strength;
            web.color = color;
        }
    }
}
