using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Drives a kinematic NPC along grid waypoints in FixedUpdate and tracks movement progress.
    // It also gives every NPC a solid body for Pip, and they step aside for each other.
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class NPCMover : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 2f;
        [SerializeField] private float stuckTime = 1.5f;
        [SerializeField] private float arriveDistance = 0.3f;

        private const float BodyRadius = 0.27f;
        private const float BodyHeight = 0.18f;    // middle of the body above the feet
        private const float KeepAway = 0.62f;      // between two NPCs
        private const string NpcLayer = "NPC";
        private const string PlayerLayer = "Train"; // Pip's layer

        private readonly Collider2D[] others = new Collider2D[8];
        private ContactFilter2D npcFilter;
        private Rigidbody2D body;
        private GridBuilder grid;
        private List<Vector3> path = new List<Vector3>();
        private int pathIndex;
        private Vector3 destination;
        private bool hasDestination;
        private Vector2 lastPosition;
        private float stuckTimer;

        public bool HasPath => path != null && pathIndex < path.Count;
        public bool HasDestination => hasDestination;
        public bool HasArrived => hasDestination && Vector2.Distance(body.position, destination) <= arriveDistance;
        public Vector3 Destination => destination;
        public int PathIndex => pathIndex;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            lastPosition = body.position;
            MakeSolid();
        }

        // The NPC layer touches nothing by default, so this collider asks for Pip's layer itself.
        private void MakeSolid()
        {
            int layer = LayerMask.NameToLayer(NpcLayer);
            npcFilter = new ContactFilter2D { useTriggers = false };
            npcFilter.SetLayerMask(1 << layer);
            if (gameObject.layer != layer || TryGetComponent(out Collider2D _))
                return;
            var circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = BodyRadius;
            circle.offset = Vector2.up * BodyHeight;
            circle.includeLayers = LayerMask.GetMask(PlayerLayer);
            circle.layerOverridePriority = 1;
        }

        // Pushes the step to the side when another NPC stands close in front.
        private Vector2 StepAside(Vector2 from, Vector2 step)
        {
            int count = Physics2D.OverlapCircle(from + step + Vector2.up * BodyHeight, KeepAway, npcFilter, others);
            Vector2 result = step;
            for (int i = 0; i < count; i++)
            {
                if (others[i].attachedRigidbody == body || others[i].attachedRigidbody == null)
                    continue;
                Vector2 away = from - others[i].attachedRigidbody.position;
                if (Vector2.Dot(step, away) >= 0f)
                    continue; // it is already walking away
                Vector2 side = new Vector2(-away.y, away.x).normalized;
                if (Vector2.Dot(side, step) < 0f)
                    side = -side;
                result = (side + away.normalized * 0.4f).normalized * step.magnitude;
            }
            if (result != step && grid != null)
            {
                Vector3Int cell = grid.WorldToCell(from + result);
                if (cell != grid.WorldToCell(from) && !grid.RefreshCell(cell))
                    return step;
            }
            return result;
        }

        public void Configure(float speed, float stuckDuration, float arrivalDistance)
        {
            moveSpeed = Mathf.Max(0f, speed);
            stuckTime = Mathf.Max(0.1f, stuckDuration);
            arriveDistance = Mathf.Max(0.01f, arrivalDistance);
        }

        public void SetPath(GridBuilder grid, List<Vector3Int> cells, Vector3 target)
        {
            this.grid = grid;
            path = new List<Vector3>();
            pathIndex = 0;
            destination = target;
            hasDestination = true;
            stuckTimer = 0f;

            if (cells != null && grid != null)
            {
                foreach (Vector3Int cell in cells)
                    path.Add(grid.CellToWorld(cell));
            }

            if (path.Count > 0 && Vector2.Distance(path[path.Count - 1], target) > 0.01f)
                path.Add(target);

            while (pathIndex < path.Count &&
                   Vector2.Distance(body.position, path[pathIndex]) <= arriveDistance * 0.5f)
                pathIndex++;

            lastPosition = body.position;
        }

        public void ClearPath()
        {
            path.Clear();
            pathIndex = 0;
            hasDestination = false;
            stuckTimer = 0f;
        }

        private void FixedUpdate()
        {
            if (!HasPath)
                return;

            Vector2 current = body.position;

            if (Vector2.Distance(current, lastPosition) < 0.005f)
                stuckTimer += Time.fixedDeltaTime;
            else
                stuckTimer = 0f;
            lastPosition = current;

            Vector2 next = path[pathIndex];

            // Kinematic bodies pass through colliders, so check the next cell ourselves.
            // If it is blocked, wait here: the stuck timer runs and the state repaths around it.
            if (grid != null)
            {
                Vector3Int nextCell = grid.WorldToCell(next);
                if (nextCell != grid.WorldToCell(current) && !grid.RefreshCell(nextCell))
                    return;
            }

            Vector2 direction = next - current;

            if (direction.magnitude <= arriveDistance * 0.5f)
            {
                pathIndex++;
                return;
            }

            Vector2 step = direction.normalized * moveSpeed * Time.fixedDeltaTime;
            if (step.magnitude > direction.magnitude)
                step = direction;

            body.MovePosition(current + StepAside(current, step));
        }

        public bool ConsumeStuck()
        {
            if (stuckTimer < stuckTime)
                return false;

            stuckTimer = 0f;
            return true;
        }
    }
}
