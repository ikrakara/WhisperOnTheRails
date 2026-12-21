using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Marks a trigger area (stepping stone, bridge) where Pip can stand above water.
    [RequireComponent(typeof(Collider2D))]
    public sealed class SafeGround : MonoBehaviour { }
}
