using UnityEngine;

namespace WhisperOnTheRails.Rail
{
    public enum JunctionExit
    {
        Left = -1,
        Right = 1
    }

    // Two-exit switch at the end of a RailPath (plan: waypoint lists + two-exit junction instead of a rail graph).
    // Both exit paths start with the same first tile (sharedLength), so a late choice can move the train
    // to the other branch without rewinding (junction late-choice window).
    public class Junction : MonoBehaviour
    {
        [SerializeField, Tooltip("Exit taken when the player steers left (A / left stick left)")]
        private RailPath leftExit;
        [SerializeField, Tooltip("Exit taken when the player steers right (D / left stick right)")]
        private RailPath rightExit;
        [SerializeField, Tooltip("Exit taken when no direction was chosen")]
        private JunctionExit defaultExit = JunctionExit.Left;
        [SerializeField, Min(0f), Tooltip("Length both exits share before they split (1 tile)")]
        private float sharedLength = 1f;

        public JunctionExit DefaultExit => defaultExit;
        public float SharedLength => sharedLength;

        public RailPath GetExit(JunctionExit exit)
        {
            return exit == JunctionExit.Left ? leftExit : rightExit;
        }

        private void Awake()
        {
            if (leftExit == null || rightExit == null)
            {
                Debug.LogError($"[Junction] '{name}' needs both a left and a right exit path.", this);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
