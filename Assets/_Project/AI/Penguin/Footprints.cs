using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.AI
{
    // The footprints of the penguin in the snow. It presses one into the ground for every step it really
    // makes, plays the step sound with it, and lets the prints fade. The badger reads them from here.
    // Only snow and ice show prints: they are drawn below bridges, platforms, rails, pits and burrows.
    public sealed class Footprints : MonoBehaviour
    {
        // One footprint: trail is the penguin it belongs to, number tells which one is newer.
        public readonly struct Print
        {
            public readonly Footprints Trail;
            public readonly int Number;
            public readonly Vector2 Position;
            public readonly float Time;
            public readonly bool LeadsToPip;

            public Print(Footprints trail, int number, Vector2 position, float time, bool leadsToPip)
            {
                Trail = trail;
                Number = number;
                Position = position;
                Time = time;
                LeadsToPip = leadsToPip;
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
        [SerializeField, Tooltip("Above snow, roads and ice, below everything that lies on them")] private int sortingOrder = -31810;

        private static readonly List<Footprints> Trails = new List<Footprints>(); // one for each penguin

        private readonly List<Collider2D> ice = new List<Collider2D>();
        private readonly List<Collider2D> water = new List<Collider2D>();
        private readonly List<Print> prints = new List<Print>();
        private readonly List<SpriteRenderer> shown = new List<SpriteRenderer>();
        private readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
        private Vector2 last;
        private int count;
        private int lastClip = -1;
        private Transform ground;

        // True while the penguin follows Pip: only such prints are worth a look.
        public bool LeadsToPip { get; set; }

        private void OnEnable()
        {
            Trails.Add(this);
            last = transform.position;
        }

        private void Start()
        {
            foreach (IceZone zone in FindObjectsByType<IceZone>(FindObjectsSortMode.None))
                ice.AddRange(zone.GetComponents<Collider2D>());
            foreach (WaterZone zone in FindObjectsByType<WaterZone>(FindObjectsSortMode.None))
                water.AddRange(zone.GetComponents<Collider2D>());
        }

        private void OnDisable()
        {
            Trails.Remove(this);
        }

        private void OnDestroy()
        {
            if (ground != null)
                Destroy(ground.gameObject);
        }

        // The newest print that somebody at this point can see, no matter which penguin made it.
        public static bool FindNear(Vector2 point, float range, out Print found)
        {
            found = default;
            bool any = false;
            foreach (Footprints trail in Trails)
                for (int i = trail.prints.Count - 1; i >= 0; i--)
                    if (trail.prints[i].LeadsToPip && Vector2.Distance(trail.prints[i].Position, point) <= range)
                    {
                        if (!any || trail.prints[i].Time > found.Time)
                            found = trail.prints[i];
                        any = true;
                        break; // the older ones of this trail do not matter
                    }
            return any;
        }

        // The trail goes on from one print to a newer one of the same penguin.
        public static bool FindNext(Print after, int skip, out Print found)
        {
            found = default;
            Footprints trail = after.Trail;
            if (trail == null || trail.prints.Count == 0)
                return false;
            bool any = false;
            foreach (Print print in trail.prints)
            {
                if (!print.LeadsToPip || print.Number <= after.Number)
                    continue;
                found = print; // the newest one if there are fewer than skip left
                any = true;
                if (print.Number >= after.Number + skip)
                    break;
            }
            return any;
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
            if (picture == null || Inside(water, at))
                return;
            Vector2 side = new Vector2(-way.y, way.x) * (count % 2 == 0 ? SideStep : -SideStep);
            SpriteRenderer print = free.Count > 0 ? free.Pop() : Make();
            print.transform.SetPositionAndRotation(at + side,
                Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f + Random.Range(-8f, 8f)));
            print.enabled = true;
            shown.Add(print);
            prints.Add(new Print(this, count, at, Time.time, LeadsToPip && !Inside(ice, at))); // on ice the badger loses the trail
        }

        private static bool Inside(List<Collider2D> areas, Vector2 at)
        {
            foreach (Collider2D area in areas)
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
