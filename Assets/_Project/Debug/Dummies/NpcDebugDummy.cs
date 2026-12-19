using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.DebugTools
{
    // Fake NPC that feeds the F1 overlay through INpcDebugSource, so the overlay is built without Sema's NPCs.
    // Sandbox_Ikranur only. The path is a simple L-shaped cell line, not A*.
    public class NpcDebugDummy : MonoBehaviour, INpcDebugSource
    {
        private static readonly string[] FakeStates = { "Idle", "Alert", "Approach", "Hide" };
        private const int MaxPathCells = 200;

        [SerializeField] private NpcDebugRegistry registry;
        [SerializeField] private TrainAnchor anchor;
        [SerializeField, Tooltip("Optional. Ground tilemap for cell conversion; without it Grid (0,0,0) with cell size 1 is assumed")]
        private Tilemap groundTilemap;
        [SerializeField, Tooltip("Layers that block the sight ray (Obstacle)")]
        private LayerMask sightBlockers;
        [SerializeField, Tooltip("Used when no train is registered")]
        private Transform fallbackTarget;
        [SerializeField, Min(0f)] private float detectRadius = 4f;
        [SerializeField, Min(0.1f)] private float stateInterval = 2f;
        [SerializeField, Min(0.1f)] private float repathInterval = 1f;

        private readonly List<Vector3> path = new List<Vector3>();
        private int stateIndex;
        private float stateTimer;
        private float repathTimer;
        private Vector3 rayEnd;
        private bool rayClear = true;
        private Vector3 targetCell;
        private bool repathThisFrame;

        public string StateName => FakeStates[stateIndex];
        public Vector3 DetectCenter => transform.position;
        public float DetectRadius => detectRadius;
        public Vector3 RayEnd => rayEnd;
        public bool RayClear => rayClear;
        public IReadOnlyList<Vector3> Path => path;
        public Vector3 TargetCell => targetCell;
        public bool RepathThisFrame => repathThisFrame;

        private void OnEnable()
        {
            if (registry == null)
            {
                Debug.LogError($"[NpcDebugDummy] '{name}' has no NpcDebugRegistry assigned.", this);
                return;
            }
            registry.Add(this);
        }

        private void OnDisable()
        {
            if (registry != null)
            {
                registry.Remove(this);
            }
        }

        private void Update()
        {
            repathThisFrame = false;

            stateTimer += Time.deltaTime;
            if (stateTimer >= stateInterval)
            {
                stateTimer = 0f;
                stateIndex = (stateIndex + 1) % FakeStates.Length;
            }

            Vector3 target = GetTargetPosition();
            UpdateSightRay(target);

            repathTimer += Time.deltaTime;
            Vector3 newTargetCell = CellCentre(target);
            if (newTargetCell != targetCell || repathTimer >= repathInterval)
            {
                BuildPath(newTargetCell);
            }
        }

        private Vector3 GetTargetPosition()
        {
            TrainRuntimeState train = anchor != null ? anchor.Train : null;
            if (train != null)
            {
                return train.Position;
            }
            return fallbackTarget != null ? fallbackTarget.position : transform.position + Vector3.right * 3f;
        }

        private void UpdateSightRay(Vector3 target)
        {
            Vector2 origin = transform.position;
            Vector2 toTarget = (Vector2)target - origin;
            Vector2 end = origin + Vector2.ClampMagnitude(toTarget, detectRadius);

            RaycastHit2D hit = Physics2D.Linecast(origin, end, sightBlockers);
            rayClear = hit.collider == null;
            rayEnd = rayClear ? (Vector3)end : (Vector3)hit.point;
        }

        // Walks x first, then y, one cell at a time.
        private void BuildPath(Vector3 goalCell)
        {
            path.Clear();
            Vector3 cell = CellCentre(transform.position);
            path.Add(cell);

            while (path.Count < MaxPathCells && !Mathf.Approximately(cell.x, goalCell.x))
            {
                cell.x += Mathf.Sign(goalCell.x - cell.x);
                path.Add(cell);
            }
            while (path.Count < MaxPathCells && !Mathf.Approximately(cell.y, goalCell.y))
            {
                cell.y += Mathf.Sign(goalCell.y - cell.y);
                path.Add(cell);
            }

            targetCell = goalCell;
            repathTimer = 0f;
            repathThisFrame = true;
        }

        private Vector3 CellCentre(Vector3 worldPosition)
        {
            if (groundTilemap != null)
            {
                return groundTilemap.GetCellCenterWorld(groundTilemap.WorldToCell(worldPosition));
            }
            return new Vector3(Mathf.Floor(worldPosition.x) + 0.5f, Mathf.Floor(worldPosition.y) + 0.5f, 0f);
        }
    }
}
