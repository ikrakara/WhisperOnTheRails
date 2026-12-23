using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Marks a trigger area as ice: Pip keeps sliding and turns slowly (see PipTerrain).
    [RequireComponent(typeof(Collider2D))]
    public sealed class IceZone : MonoBehaviour { }
}
