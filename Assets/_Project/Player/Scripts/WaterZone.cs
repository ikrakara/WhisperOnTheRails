using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Marks a trigger area as water (see PipWater).
    [RequireComponent(typeof(Collider2D))]
    public sealed class WaterZone : MonoBehaviour { }
}
