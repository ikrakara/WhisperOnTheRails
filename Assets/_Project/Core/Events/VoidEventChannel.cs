using System;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Event channel without a payload (horn, jump, emergency brake, pickup).
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Events/Void Event Channel", fileName = "VoidEventChannel")]
    public class VoidEventChannel : ScriptableObject
    {
        public event Action Raised;

        public void Raise()
        {
            Raised?.Invoke();
        }
    }
}
