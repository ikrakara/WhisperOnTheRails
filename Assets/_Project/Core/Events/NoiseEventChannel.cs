using System;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // What made the noise. Listeners can treat kinds differently
    // (for example, enemies ignore Whisper, Mino is drawn to it).
    public enum NoiseKind
    {
        Footstep,
        Run,
        Dash,
        Whisper,
        AcornLand,
        Bush,
        OwlAlarm,
        Interact // opening a chest or a present, knocking
    }

    // One noise in the world: where it happened, how far it can be heard and what made it.
    public readonly struct NoiseEvent
    {
        public readonly Vector2 Position;
        public readonly float Radius;
        public readonly NoiseKind Kind;
        public readonly GameObject Source;

        public NoiseEvent(Vector2 position, float radius, NoiseKind kind, GameObject source)
        {
            Position = position;
            Radius = radius;
            Kind = kind;
            Source = source;
        }

        // True if a listener at this point is inside the noise radius.
        public bool IsHeardAt(Vector2 listenerPosition)
        {
            return (listenerPosition - Position).sqrMagnitude <= Radius * Radius;
        }
    }

    // ScriptableObject event channel for noises. Emitters call Raise,
    // listeners subscribe to Raised in OnEnable and unsubscribe in OnDisable.
    [CreateAssetMenu(menuName = "Whisper on the Rails/Events/Noise Event Channel", fileName = "OnNoise")]
    public sealed class NoiseEventChannel : ScriptableObject
    {
        public event Action<NoiseEvent> Raised;

        public void Raise(NoiseEvent noise)
        {
            Raised?.Invoke(noise);
        }
    }
}
