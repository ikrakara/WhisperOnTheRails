using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A trigger area that slows Pip down, for example a deep snowdrift (see PipTerrain).
    [RequireComponent(typeof(Collider2D))]
    public sealed class SlowZone : MonoBehaviour
    {
        [SerializeField, Range(0.1f, 1f)] private float speedMultiplier = 0.55f;
        public float SpeedMultiplier => speedMultiplier;
    }
}
