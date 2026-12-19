using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Event channel with an int payload (damage, durability, seconds left, deliveries).
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Events/Int Event Channel", fileName = "IntEventChannel")]
    public class IntEventChannel : EventChannel<int>
    {
    }
}
