using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Listens to every noise and lights up the forest around it. Only things that happen away from Pip (an acorn,
    // the owl) and his whisper also get a ring; his own steps are shown by the noise meter.
    // Rings are pooled (no Instantiate during play).
    public sealed class NoiseRingSpawner : MonoBehaviour
    {
        [SerializeField] private NoiseEventChannel onNoise;
        [SerializeField] private NoiseRing ringPrefab;
        [SerializeField] private int poolSize = 24;
        [SerializeField, Tooltip("A knock is heard much further than this, but a bigger ring would light up the whole screen")]
        private float maxRing = 9f;
        [SerializeField, Range(0f, 1f), Tooltip("Lower on white snow, or the light burns Pip out")]
        private float lightScale = 1f;
        [SerializeField] private Color footstepColor = new Color(0.75f, 0.85f, 1f, 0.8f);
        [SerializeField] private Color runColor = new Color(0.55f, 0.8f, 1f, 1f);
        [SerializeField] private Color whisperColor = new Color(0.6f, 1f, 0.75f, 0.7f);
        [SerializeField] private Color acornColor = new Color(1f, 0.82f, 0.55f, 1f);

        private readonly Queue<NoiseRing> pool = new Queue<NoiseRing>();

        private void Awake()
        {
            for (int i = 0; i < poolSize; i++)
            {
                NoiseRing ring = Instantiate(ringPrefab, transform);
                ring.gameObject.SetActive(false);
                pool.Enqueue(ring);
            }
        }

        private void OnEnable()
        {
            if (onNoise != null)
                onNoise.Raised += OnNoise;
        }

        private void OnDisable()
        {
            if (onNoise != null)
                onNoise.Raised -= OnNoise;
        }

        private void OnNoise(NoiseEvent noise)
        {
            // Reuse the oldest ring.
            NoiseRing ring = pool.Dequeue();
            pool.Enqueue(ring);
            ring.Play(noise.Position, Mathf.Min(noise.Radius, maxRing), ColorFor(noise.Kind), lightScale, HasRing(noise.Kind));
        }

        private static bool HasRing(NoiseKind kind) =>
            kind == NoiseKind.AcornLand || kind == NoiseKind.OwlAlarm || kind == NoiseKind.Whisper;

        private Color ColorFor(NoiseKind kind)
        {
            switch (kind)
            {
                case NoiseKind.Run: return runColor;
                case NoiseKind.Whisper: return whisperColor;
                case NoiseKind.AcornLand: return acornColor;
                default: return footstepColor;
            }
        }
    }
}
