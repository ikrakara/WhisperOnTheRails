using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.AI
{
    // The footprints of the penguin in the snow. It presses one into the ground for every step it really
    // makes, plays the step sound with it, and lets the prints fade. The badger reads them from here.
    public sealed class Footprints : MonoBehaviour
    {
        // One footprint: number tells which one is newer.
        public readonly struct Print
        {
            public readonly int Number;
            public readonly Vector2 Position;
            public readonly float Time;

            public Print(int number, Vector2 position, float time)
            {
                Number = number;
                Position = position;
                Time = time;
            }
        }

        private const float SideStep = 0.16f; // left and right foot
        private const float FadeTime = 4f;    // the last seconds of a print

        [SerializeField] private Sprite picture;
        [SerializeField, Tooltip("Units between two footprints")] private float stepLength = 0.5f;
        [SerializeField, Tooltip("Seconds until the snow has covered a print")] private float lifeTime = 15f;
        [SerializeField, Range(0f, 1f)] private float strength = 1f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] steps;
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;
        [SerializeField] private int sortingOrder = -31500;

        private static Footprints current;

        private readonly List<Collider2D> ice = new List<Collider2D>(); // and water
        private readonly List<Print> prints = new List<Print>();
        private readonly List<SpriteRenderer> shown = new List<SpriteRenderer>();
        private readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
        private Vector2 last;
        private int count;
        private int lastClip = -1;
        private Transform ground;

        private void OnEnable()
        {
            current = this;
            last = transform.position;
        }

        private void Start()
        {
            foreach (IceZone zone in FindObjectsByType<IceZone>(FindObjectsSortMode.None))
                ice.AddRange(zone.GetComponents<Collider2D>());
            foreach (WaterZone zone in FindObjectsByType<WaterZone>(FindObjectsSortMode.None))
                ice.AddRange(zone.GetComponents<Collider2D>());
        }

        private void OnDisable()
        {
            if (current == this)
                current = null;
        }

        private void OnDestroy()
        {
            if (ground != null)
                Destroy(ground.gameObject);
        }

        // The newest print that somebody at this point can see.
        public static bool FindNear(Vector2 point, float range, out Print found)
        {
            found = default;
            if (current == null)
                return false;
            for (int i = current.prints.Count - 1; i >= 0; i--)
                if (Vector2.Distance(current.prints[i].Position, point) <= range)
                {
                    found = current.prints[i];
                    return true;
                }
            return false;
        }

        // The trail goes on from one print to a newer one.
        public static bool FindNext(int after, int skip, out Print found)
        {
            found = default;
            if (current == null || current.prints.Count == 0)
                return false;
            Print newest = current.prints[current.prints.Count - 1];
            if (newest.Number <= after)
                return false;
            found = newest;
            foreach (Print print in current.prints)
                if (print.Number >= after + skip)
                {
                    found = print;
                    break;
                }
            return true;
        }

        private void Update()
        {
            Fade();
            Vector2 now = transform.position;
            Vector2 way = now - last;
            if (way.magnitude < stepLength)
                return;
            last = now - way.normalized * (way.magnitude % stepLength); // keeps the beat even when frames are slow
            count++;
            PlayStep();
            Press(now, way.normalized);
        }

        private void Press(Vector2 at, Vector2 way)
        {
            if (picture == null || OnIce(at))
                return;
            Vector2 side = new Vector2(-way.y, way.x) * (count % 2 == 0 ? SideStep : -SideStep);
            SpriteRenderer print = free.Count > 0 ? free.Pop() : Make();
            print.transform.SetPositionAndRotation(at + side,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f + Random.Range(-8f, 8f)));
            print.enabled = true;
            shown.Add(print);
            prints.Add(new Print(count, at, Time.time));
        }

        // No prints on ice and water: there the badger loses the trail.
        private bool OnIce(Vector2 at)
        {
            foreach (Collider2D area in ice)
                if (area != null && area.OverlapPoint(at))
                    return true;
            return false;
        }

        private SpriteRenderer Make()
        {
            if (ground == null)
                ground = new GameObject("Penguin Footprints").transform;
            var print = new GameObject("Print").AddComponent<SpriteRenderer>();
            print.transform.SetParent(ground);
            print.sprite = picture;
            print.sortingOrder = sortingOrder;
            return print;
        }

        private void Fade()
        {
            while (prints.Count > 0 && Time.time - prints[0].Time >= lifeTime)
            {
                shown[0].enabled = false;
                free.Push(shown[0]);
                shown.RemoveAt(0);
                prints.RemoveAt(0);
            }
            for (int i = 0; i < prints.Count; i++)
            {
                float left = lifeTime - (Time.time - prints[i].Time);
                shown[i].color = new Color(1f, 1f, 1f, strength * Mathf.Clamp01(left / FadeTime));
            }
        }

        // One sound for every step, so a faster penguin sounds faster too. Never the same clip twice.
        private void PlayStep()
        {
            if (audioSource == null || steps == null || steps.Length == 0)
                return;
            int clip = Random.Range(0, steps.Length);
            if (clip == lastClip)
                clip = (clip + 1) % steps.Length;
            lastClip = clip;
            audioSource.pitch = Random.Range(1.12f, 1.3f); // small feet
            audioSource.PlayOneShot(steps[clip], volume);
        }
    }
}
