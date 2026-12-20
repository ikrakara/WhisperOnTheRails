using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Rail
{
    // Ordered waypoints (child transforms) the train follows; turns a travelled distance into a world position.
    // A path either loops, continues into Next, or ends at a Junction that picks one of two exit paths.
    // Rail blockers (switch barriers) register here so the train can stop in front of them.
    public class RailPath : MonoBehaviour
    {
        [SerializeField, Tooltip("Connect the last waypoint back to the first one")]
        private bool loop = true;
        [SerializeField, Min(0f), Tooltip("Where the train starts on this path (units from the first waypoint)")]
        private float trainStartDistance;
        [SerializeField, Tooltip("Path that continues after the last waypoint (Loop off, no junction)")]
        private RailPath next;
        [SerializeField, Tooltip("Switch at the last waypoint; it chooses between two exit paths")]
        private Junction junctionAtEnd;

        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<float> cumulative = new List<float>();
        private readonly List<IRailBlocker> blockers = new List<IRailBlocker>();
        private float length;

        public bool Loop => loop;
        public float Length => length;
        public float TrainStartDistance => trainStartDistance;
        public RailPath Next => next;
        public Junction JunctionAtEnd => junctionAtEnd;

        private void Awake()
        {
            Rebuild();
        }

        // Reads the child waypoints and caches segment lengths.
        public void Rebuild()
        {
            points.Clear();
            cumulative.Clear();

            foreach (Transform child in transform)
            {
                points.Add(child.position);
            }
            if (loop && points.Count > 1)
            {
                points.Add(points[0]);
            }

            length = 0f;
            cumulative.Add(0f);
            for (int i = 1; i < points.Count; i++)
            {
                length += Vector2.Distance(points[i - 1], points[i]);
                cumulative.Add(length);
            }

            if (points.Count < 2)
            {
                Debug.LogWarning($"[RailPath] '{name}' needs at least 2 child waypoints.", this);
            }
        }

        public Vector2 GetPoint(float distance)
        {
            if (points.Count == 0)
            {
                return transform.position;
            }
            if (points.Count == 1 || length <= 0f)
            {
                return points[0];
            }

            distance = Mathf.Clamp(distance, 0f, length);
            for (int i = 0; i < points.Count - 1; i++)
            {
                if (distance <= cumulative[i + 1])
                {
                    float segment = cumulative[i + 1] - cumulative[i];
                    float t = segment > 0f ? (distance - cumulative[i]) / segment : 0f;
                    return Vector2.Lerp(points[i], points[i + 1], t);
                }
            }
            return points[points.Count - 1];
        }

        // Distance along the path of the point closest to a world position (used to place blockers).
        public float GetClosestDistance(Vector2 worldPosition)
        {
            float bestDistance = 0f;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < points.Count - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 ab = points[i + 1] - a;
                float sqrLength = ab.sqrMagnitude;
                float t = sqrLength > 0f ? Mathf.Clamp01(Vector2.Dot(worldPosition - a, ab) / sqrLength) : 0f;
                Vector2 closest = a + ab * t;
                float sqr = (worldPosition - closest).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    bestDistance = cumulative[i] + (cumulative[i + 1] - cumulative[i]) * t;
                }
            }
            return bestDistance;
        }

        public void RegisterBlocker(IRailBlocker blocker)
        {
            if ((blocker as UnityEngine.Object) != null && !blockers.Contains(blocker))
            {
                blockers.Add(blocker);
            }
        }

        public void UnregisterBlocker(IRailBlocker blocker)
        {
            blockers.Remove(blocker);
        }

        // True if a closed blocker's stop point lies within the next step; stopAt is the nearest such point.
        public bool TryGetBlockingStop(float distance, float step, out float stopAt)
        {
            stopAt = 0f;
            float nearestAhead = float.MaxValue;
            foreach (IRailBlocker blocker in blockers)
            {
                if ((blocker as UnityEngine.Object) == null || !blocker.IsBlocking)
                {
                    continue;
                }

                float ahead = loop && length > 0f
                    ? Mathf.Repeat(blocker.StopDistance - distance, length)
                    : blocker.StopDistance - distance;
                if (ahead >= 0f && ahead <= step && ahead < nearestAhead)
                {
                    nearestAhead = ahead;
                    stopAt = blocker.StopDistance;
                }
            }
            return nearestAhead < float.MaxValue;
        }

        private void OnDrawGizmos()
        {
            int count = transform.childCount;
            if (count < 2)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            for (int i = 0; i < count - 1; i++)
            {
                Gizmos.DrawLine(transform.GetChild(i).position, transform.GetChild(i + 1).position);
            }
            if (loop)
            {
                Gizmos.DrawLine(transform.GetChild(count - 1).position, transform.GetChild(0).position);
            }
        }
    }
}
