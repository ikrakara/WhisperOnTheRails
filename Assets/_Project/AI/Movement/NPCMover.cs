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
        private const float StraightWidth = 0.32f; // half the width a straight way must have
        private const float LookAhead = 0.6f;      // how far in front it checks for something new in the way
        private const float Progress = 0.02f;
        private const float BlockedHurry = 4f;     // something stands in the way: look for another one soon
        private const float SideRoom = 0.35f;      // free ground it needs to walk around another NPC
        private const float SideMemory = 0.3f;
        private const float PushPast = 0.5f;       // no progress for this long next to another NPC: walk past it
        private const float PassTime = 1.5f;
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
        private float nearestToNext; // the closest it came to the next point: no progress means stuck
        private float stuckTimer;
        private float side = 1f;       // it goes around another NPC on this side
        private float besideUntil;
        private float changedSideAt = -100f;
        private float passUntil;

        // Somebody stands where it wants to go: it stops next to him. A recipient has to reach his place and does not.
        public bool StopsShort { get; set; } = true;
        public bool HasPath => path != null && pathIndex < path.Count;
        public bool HasDestination => hasDestination;
        public bool HasArrived => hasDestination && Vector2.Distance(body.position, destination) <= arriveDistance;
        public Vector3 Destination => destination;
        public int PathIndex => pathIndex;
        public IReadOnlyList<Vector3> Points => path;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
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

        // Walks around another NPC that is close in front. It keeps to one side, so it does not tremble.
        // Between a bush and a tree there may be no room for that: then it simply walks past.
        private Vector2 StepAside(Vector2 from, Vector2 step)
        {
            if (stuckTimer > PushPast)
                passUntil = Time.time + PassTime;
            if (Time.time < passUntil)
                return step;

            int count = Physics2D.OverlapCircle(from + step + Vector2.up * BodyHeight, KeepAway, npcFilter, others);
            Vector2 result = step;
            for (int i = 0; i < count; i++)
            {
                Rigidbody2D other = others[i].attachedRigidbody;
                if (other == body || other == null)
                    continue;
                Vector2 away = from - other.position;
                if (Vector2.Dot(step, away) >= 0f)
                    continue; // it is already walking away
                if (StandsOnMyGoal(other))
                {
                    if (!StopsShort)
                        continue;
                    ClearPath();
                    destination = from; // near enough: it has arrived
                    hasDestination = true;
                    return Vector2.zero;
                }
                if (Time.time > besideUntil)
                    side = Vector2.Dot(new Vector2(-away.y, away.x), step) >= 0f ? 1f : -1f;
                besideUntil = Time.time + SideMemory;
                if (!TryGoRound(from, away, step.magnitude, out result))
                {
                    passUntil = Time.time + PassTime;
                    return step;
                }
            }
            return result;
        }

        // One side first, then the other one, but not back and forth.
        private bool TryGoRound(Vector2 from, Vector2 away, float length, out Vector2 result)
        {
            Vector2 apart = away.normalized;
            float push = Mathf.Clamp01((KeepAway + BodyRadius - away.magnitude) / 0.1f) * 0.4f;
            Vector2 way = (new Vector2(-apart.y, apart.x) * side + apart * push).normalized;
            if (!HasRoom(from, way))
            {
                if (Time.time < changedSideAt + PassTime)
                {
                    result = Vector2.zero;
                    return false;
                }
                changedSideAt = Time.time;
                side = -side;
                way = new Vector2(-apart.y, apart.x) * side;
            }
            result = way * length;
            return HasRoom(from, way);
        }

        private bool HasRoom(Vector2 from, Vector2 way)
        {
            if (grid == null)
                return true;
            Vector3Int cell = grid.WorldToCell(from + way * SideRoom);
            return cell == grid.WorldToCell(from) || grid.RefreshCell(cell);
        }

        private bool StandsOnMyGoal(Rigidbody2D other) =>
            Vector2.Distance(destination, other.position) < KeepAway + BodyRadius &&
            !(other.TryGetComponent(out NPCMover mover) && mover.HasPath);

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
            nearestToNext = float.MaxValue;

            if (cells != null && grid != null)
            {
                // Not the first cell: it stands in it already, and going back to its middle would cost a step
                // at every new path of a chase.
                var points = new List<Vector3>();
                for (int i = 1; i < cells.Count; i++)
                    points.Add(grid.CellToWorld(cells[i]));
                if (points.Count == 0 || Vector2.Distance(points[points.Count - 1], target) > 0.01f)
                    points.Add(target);
                Straighten(points);
            }

            while (pathIndex < path.Count &&
                   Vector2.Distance(body.position, path[pathIndex]) <= arriveDistance * 0.5f)
                pathIndex++;
        }

        // A* walks up, down, left and right. Here it leaves out the points it can cut off, so it walks straight
        // over open ground and not like on stairs (which made it a third slower than the player).
        private void Straighten(List<Vector3> points)
        {
            Vector2 from = body.position;
            for (int i = 0; i < points.Count; i++)
            {
                bool last = i == points.Count - 1;
                if (!last && grid.IsStraightWayFree(from, points[i + 1], StraightWidth))
                    continue;
                path.Add(points[i]);
                from = points[i];
            }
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

            Vector2 next = path[pathIndex];
            Vector2 direction = next - current;

            // Trembling on the spot is no progress: only coming closer to the next point counts.
            float left = direction.magnitude;
            if (left < nearestToNext - Progress)
            {
                nearestToNext = left;
                stuckTimer = 0f;
            }
            else
            {
                stuckTimer += Time.fixedDeltaTime;
            }

            // Kinematic bodies pass through colliders, so check the next cell ourselves.
            // If it is blocked, wait here: the stuck timer runs and the state repaths around it.
            if (grid != null)
            {
                Vector3Int nextCell = grid.WorldToCell(current + Vector2.ClampMagnitude(direction, LookAhead));
                if (nextCell != grid.WorldToCell(current) && !grid.RefreshCell(nextCell))
                {
                    stuckTimer += Time.fixedDeltaTime * BlockedHurry;
                    return;
                }
            }

            if (left <= arriveDistance * 0.5f)
            {
                pathIndex++;
                nearestToNext = float.MaxValue;
                return;
            }

            Vector2 step = direction.normalized * moveSpeed * Time.fixedDeltaTime;
            if (step.magnitude > left)
                step = direction;

            Vector2 move = StepAside(current, step);
            if (move != Vector2.zero)
                body.MovePosition(current + move);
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
