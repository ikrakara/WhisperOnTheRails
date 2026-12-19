using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Rail
{
    // Ordered waypoints (child transforms) the train follows; turns a travelled distance into a world position.
    public class RailPath : MonoBehaviour
    {
        [SerializeField, Tooltip("Connect the last waypoint back to the first one")]
        private bool loop = true;

        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<float> cumulative = new List<float>();
        private float length;

        public bool Loop => loop;
        public float Length => length;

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
