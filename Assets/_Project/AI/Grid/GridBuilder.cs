using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WhisperOnTheRails.AI
{
    // Builds the walkability grid once on start and validates marker placement and reachability.
    [DefaultExecutionOrder(-100)]
    public sealed class GridBuilder : MonoBehaviour
    {
        [SerializeField] private Tilemap groundTilemap;
        [SerializeField] private LayerMask blockingMask;
        [SerializeField] private Vector2 probeSize = new Vector2(0.8f, 0.8f);
        [SerializeField, Tooltip("Water: the animals do not swim, so Pip can get away over the stones")]
        private Collider2D[] deepWater;
        [SerializeField] private Transform[] markers;
        [SerializeField] private bool drawGizmos = true;

        private const float LookAgain = 3f; // seconds until a cell that got blocked during play is checked again

        private readonly Dictionary<Vector3Int, float> blockedForNow = new Dictionary<Vector3Int, float>();
        private BoundsInt bounds;
        private bool[,] walkable;
        private readonly Collider2D[] overlapHits = new Collider2D[16];
        private ContactFilter2D filter;

        public BoundsInt Bounds => bounds;
        public bool IsBuilt => walkable != null;

        private void Start()
        {
            Physics2D.SyncTransforms();
            Build();
        }

        public void Build()
        {
            if (groundTilemap == null)
            {
                Debug.LogError("GridBuilder requires a Ground Tilemap.", this);
                walkable = null;
                return;
            }

            groundTilemap.CompressBounds();
            bounds = groundTilemap.cellBounds;
            walkable = new bool[bounds.size.x, bounds.size.y];

            filter = new ContactFilter2D();
            filter.useTriggers = true;
            filter.SetLayerMask(blockingMask);

            for (int x = 0; x < bounds.size.x; x++)
            {
                for (int y = 0; y < bounds.size.y; y++)
                {
                    Vector3Int cell = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);
                    if (!groundTilemap.HasTile(cell))
                    {
                        walkable[x, y] = false;
                        continue;
                    }

                    walkable[x, y] = IsCellFree(cell);
                }
            }
        }

        // Re-probes one cell at runtime (e.g. an obstacle dropped on a path) and stores the result.
        public bool RefreshCell(Vector3Int cell)
        {
            if (walkable == null || !bounds.Contains(cell))
                return false;

            bool free = groundTilemap.HasTile(cell) && IsCellFree(cell);
            walkable[cell.x - bounds.xMin, cell.y - bounds.yMin] = free;
            if (free)
                blockedForNow.Remove(cell);
            else
                blockedForNow[cell] = Time.time + LookAgain; // the giraffe walks on; the cell must not stay closed
            return free;
        }

        private bool IsCellFree(Vector3Int cell)
        {
            Vector2 center = groundTilemap.GetCellCenterWorld(cell);
            if (deepWater != null)
                foreach (Collider2D water in deepWater)
                    if (water != null && water.OverlapPoint(center))
                        return false;
            return Physics2D.OverlapBox(center, probeSize, 0f, filter, overlapHits) == 0;
        }

        public bool IsWalkable(Vector3Int cell)
        {
            if (walkable == null || !bounds.Contains(cell))
                return false;

            if (walkable[cell.x - bounds.xMin, cell.y - bounds.yMin])
                return true;
            return blockedForNow.TryGetValue(cell, out float again) && Time.time >= again && RefreshCell(cell);
        }

        // Can an animal walk straight from one point to the other? Looks at the cells under both of its sides.
        public bool IsStraightWayFree(Vector2 from, Vector2 to, float halfWidth)
        {
            Vector2 way = to - from;
            Vector2 side = new Vector2(-way.y, way.x).normalized * halfWidth;
            int steps = Mathf.Max(1, Mathf.CeilToInt(way.magnitude / 0.2f));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = from + way * ((float)i / steps);
                if (!IsWalkable(WorldToCell(p)) || !IsWalkable(WorldToCell(p + side)) || !IsWalkable(WorldToCell(p - side)))
                    return false;
            }
            return true;
        }

        public Vector3Int WorldToCell(Vector3 position)
        {
            return groundTilemap.WorldToCell(position);
        }

        public Vector3 CellToWorld(Vector3Int cell)
        {
            return groundTilemap.GetCellCenterWorld(cell);
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmos || walkable == null)
                return;

            for (int x = 0; x < bounds.size.x; x++)
            {
                for (int y = 0; y < bounds.size.y; y++)
                {
                    Vector3Int cell = new Vector3Int(bounds.xMin + x, bounds.yMin + y, 0);
                    Gizmos.color = walkable[x, y]
                        ? new Color(0.2f, 0.85f, 0.3f, 0.35f)
                        : new Color(0.95f, 0.2f, 0.2f, 0.45f);
                    Gizmos.DrawWireCube(CellToWorld(cell), Vector3.one * 0.9f);
                }
            }
        }

        [ContextMenu("Validate")]
        private void Validate()
        {
            Physics2D.SyncTransforms();
            Build();

            if (walkable == null)
                return;

            int warnings = 0;
            List<Transform> validMarkers = new List<Transform>();

            if (markers == null || markers.Length == 0)
            {
                Debug.LogWarning("GridBuilder Validate: no markers assigned.", this);
                warnings++;
            }
            else
            {
                foreach (Transform marker in markers)
                {
                    if (marker == null)
                    {
                        Debug.LogWarning("GridBuilder Validate: null marker entry found.", this);
                        warnings++;
                        continue;
                    }

                    Vector3Int cell = WorldToCell(marker.position);
                    if (!IsWalkable(cell))
                    {
                        Debug.LogWarning("Marker is not on a walkable cell: " + marker.name, marker);
                        warnings++;
                    }
                    else
                    {
                        validMarkers.Add(marker);
                    }
                }
            }

            if (validMarkers.Count > 1)
            {
                Vector3Int firstCell = WorldToCell(validMarkers[0].position);
                for (int i = 1; i < validMarkers.Count; i++)
                {
                    Vector3Int targetCell = WorldToCell(validMarkers[i].position);
                    if (AStarPathfinder.FindPath(this, firstCell, targetCell) == null)
                    {
                        Debug.LogWarning("No A* path between markers: " + validMarkers[0].name + " and " + validMarkers[i].name, this);
                        warnings++;
                    }
                }
            }

            if (warnings == 0)
                Debug.Log("GridBuilder Validate: OK", this);
            else
                Debug.LogWarning("GridBuilder Validate finished with " + warnings + " warning(s).", this);
        }
    }
}
