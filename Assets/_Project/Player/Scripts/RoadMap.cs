using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Knows where the road is. The mask is a small readable picture of the whole map: white = road, bridge or platform.
    public sealed class RoadMap : MonoBehaviour
    {
        [SerializeField] private Texture2D mask;
        [SerializeField, Tooltip("Width and height of the map in units; its middle is this object")] private Vector2 mapSize = new Vector2(60f, 40f);

        public bool Contains(Vector2 point)
        {
            Vector2 way = point - (Vector2)transform.position;
            return mask.GetPixelBilinear(way.x / mapSize.x + 0.5f, way.y / mapSize.y + 0.5f).r > 0.5f;
        }
    }
}
