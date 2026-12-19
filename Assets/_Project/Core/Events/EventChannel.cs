using System;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Base class for ScriptableObject event channels with one payload. Channels hold no state.
    // Listeners subscribe in OnEnable and unsubscribe in OnDisable.
    public abstract class EventChannel<T> : ScriptableObject
    {
        public event Action<T> Raised;

        public void Raise(T value)
        {
            Raised?.Invoke(value);
        }
    }
}
