using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Holds assigned FleePoint markers and selects the one farthest from a given point.
    public sealed class FleePointSet : MonoBehaviour
    {
        [SerializeField] private FleePoint[] points;

        public FleePoint[] Points => points;

        public Transform GetFarthestFrom(Vector3 position)
        {
            Transform farthest = null;
            float maxDistanceSqr = float.MinValue;

            if (points == null)
                return null;

            foreach (FleePoint point in points)
            {
                if (point == null)
                    continue;

                float distSqr = (point.transform.position - position).sqrMagnitude;
                if (distSqr > maxDistanceSqr)
                {
                    maxDistanceSqr = distSqr;
                    farthest = point.transform;
                }
            }

            return farthest;
        }
    }
}
