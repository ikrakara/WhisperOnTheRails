using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Marks a trigger area as ice: Pip keeps sliding and turns slowly (see PipTerrain).
    // Gentle ice only makes his stops a little longer: he must be able to stand at the edge of the lake.
    [RequireComponent(typeof(Collider2D))]
    public sealed class IceZone : MonoBehaviour
    {
        [SerializeField] private bool gentle;

        public bool Gentle => gentle;
    }
}
