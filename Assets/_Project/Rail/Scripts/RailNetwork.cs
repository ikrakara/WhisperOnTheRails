using UnityEngine;

namespace WhisperOnTheRails.Rail
{
    // Sits on the root of a Rails prefab and tells the train which path it starts on.
    // The train looks it up once in Awake (prefabs never reference each other).
    public class RailNetwork : MonoBehaviour
    {
        [SerializeField] private RailPath startPath;

        public RailPath StartPath => startPath;
    }
}
