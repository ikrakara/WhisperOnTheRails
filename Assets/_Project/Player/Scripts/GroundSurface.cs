using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A trigger area that changes how loud Pip's steps are (dry leaves = loud, moss = quiet)
    // and which footstep sounds play on it.
    [RequireComponent(typeof(Collider2D))]
    public sealed class GroundSurface : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float noiseMultiplier = 1f;
        [SerializeField] private AudioClip[] footsteps;

        public float NoiseMultiplier => noiseMultiplier;

        public AudioClip RandomFootstep()
        {
            if (footsteps == null || footsteps.Length == 0)
                return null;
            return footsteps[Random.Range(0, footsteps.Length)];
        }
    }
}
