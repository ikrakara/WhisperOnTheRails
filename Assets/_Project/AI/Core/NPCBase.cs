using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Shared base component providing pathfinding, perception helpers and debug state exposure.
    public abstract class NPCBase : MonoBehaviour, INpcDebugSource
    {
        [Header("Shared References")]
        [SerializeField] protected NPCData data;
        [SerializeField] protected GridBuilder grid;
        [SerializeField] protected NPCMover mover;
        [SerializeField] protected NPCPerception perception;
        [SerializeField] private NpcDebugRegistry debugRegistry;
        [SerializeField] protected Animator animator;
        [SerializeField] protected Transform spriteRoot;

        protected readonly NPCStateMachine stateMachine = new NPCStateMachine();
        protected readonly List<Vector3> debugPath = new List<Vector3>();
        protected Vector3 targetCell;
        protected bool repathThisFrame;
        private bool trainVisible;
        private int debugPathConsumed;

        public string StateName => stateMachine.CurrentState != null ? stateMachine.CurrentState.GetType().Name : "None";
        public Vector3 DetectCenter => transform.position;
        public virtual float DetectRadius => data != null ? data.sightRange : 0f;
        public Vector3 RayEnd => perception != null ? perception.RayEnd : transform.position;
        public bool RayClear => perception != null && perception.RayClear;
        public IReadOnlyList<Vector3> Path => debugPath;
        public Vector3 TargetCell => targetCell;
        public bool RepathThisFrame => repathThisFrame;

        protected virtual void Awake()
        {
            if (mover == null)
                mover = GetComponent<NPCMover>();
            if (perception == null)
                perception = GetComponent<NPCPerception>();

            if (data != null && mover != null)
                mover.Configure(data.moveSpeed, data.stuckTime, data.arriveDistance);

            targetCell = transform.position;
        }

        protected virtual void OnEnable()
        {
            if (debugRegistry != null)
                debugRegistry.Add(this);
        }

        protected virtual void OnDisable()
        {
            stateMachine.Stop();
            if (debugRegistry != null)
                debugRegistry.Remove(this);
        }

        // An NPC from a prefab does not know the scene yet: it asks another animal for the grid and the player.
        protected void BorrowSceneFrom(NPCBase other)
        {
            grid = other.grid;
            debugRegistry = other.debugRegistry;
            if (perception == null)
                perception = GetComponent<NPCPerception>();
            perception.UseAnchorOf(other.perception);
        }

        protected bool ValidateBaseReferences()
        {
            if (data == null || grid == null || !grid.IsBuilt || mover == null ||
                perception == null || !perception.HasTrainAnchor || debugRegistry == null)
            {
                Debug.LogError("NPC is missing NPCData, built GridBuilder, NPCMover, NPCPerception/TrainAnchor or NpcDebugRegistry.", this);
                return false;
            }

            return true;
        }

        protected virtual void Update()
        {
            repathThisFrame = false;
            trainVisible = data != null && perception != null && perception.CanSeeTrain(data.sightRange);
            stateMachine.Tick();
            TrimDebugPath();
            if (animator != null && mover != null && data != null)
                animator.SetFloat("Speed", mover.HasPath ? data.moveSpeed : 0f);
        }

        protected void ChangeState(IState next)
        {
            stateMachine.ChangeState(next);
        }

        protected bool SetDestination(Transform destination)
        {
            if (destination == null)
            {
                ClearMovement();
                return false;
            }

            return SetDestination(destination.position);
        }

        // orNearest: when there is no way (the player stands on a stone in the river), go as near as possible.
        protected bool SetDestination(Vector3 destination, bool orNearest = false)
        {
            if (grid == null || mover == null || !grid.IsBuilt)
            {
                ClearMovement();
                return false;
            }

            Vector3Int start = grid.WorldToCell(transform.position);
            Vector3Int goal = grid.WorldToCell(destination);
            List<Vector3Int> cells = AStarPathfinder.FindPath(grid, start, goal, orNearest);
            if (cells == null)
            {
                ClearMovement();
                return false;
            }

            Vector3Int end = cells[cells.Count - 1];
            if (end != goal)
                destination = grid.CellToWorld(end);
            mover.SetPath(grid, cells, destination);
            debugPath.Clear();
            debugPathConsumed = 0;
            debugPath.AddRange(mover.Points);

            targetCell = grid.CellToWorld(end);
            repathThisFrame = true;
            return true;
        }

        protected bool HasArrived => mover != null && mover.HasArrived;

        public bool RepathCurrentDestination()
        {
            return mover != null && mover.HasDestination && SetDestination(mover.Destination);
        }

        public void ClearMovement()
        {
            if (mover != null)
                mover.ClearPath();
            debugPath.Clear();
            debugPathConsumed = 0;
            targetCell = transform.position;
        }

        // Select an animal in the Scene view: how far it sees, and green = it sees the player now.
        protected virtual void OnDrawGizmosSelected()
        {
            if (data == null)
                return;
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, data.sightRange);
            if (!Application.isPlaying)
                return;
            Gizmos.color = RayClear ? Color.green : Color.red;
            Gizmos.DrawLine(transform.position, RayEnd);
        }

        private void TrimDebugPath()
        {
            if (mover == null || debugPath.Count == 0)
                return;

            int remove = Mathf.Min(mover.PathIndex - debugPathConsumed, debugPath.Count);
            if (remove > 0)
            {
                debugPath.RemoveRange(0, remove);
                debugPathConsumed += remove;
            }
        }

        // Where the NPC looks when it does not simply face its way; zero = the way it walks (read by SpriteFacing).
        public virtual Vector2 LookDirection => Vector2.zero;
        public NpcLook FindLook(Sprite inScene) => data != null ? data.FindLook(inScene) : null;

        public NPCMover Mover => mover;
        public GridBuilder Grid => grid;
        public TrainRuntimeState CurrentTrain => Train;
        public bool IsTrainHeard() => perception != null && perception.CanHearTrain();
        public bool SetMoveTarget(Transform target) => SetDestination(target);
        public bool SetMoveTarget(Vector3 target) => SetDestination(target);
        public bool SetMoveTargetNear(Vector3 target) => SetDestination(target, true);
        public bool ArrivedAtTarget => HasArrived;
        public void SetMoving(bool moving) => SetMovingAnimation(moving);
        public void SetHiddenState(bool hidden) => SetHidden(hidden);

        // True while the NPC hides behind cover (read by SpriteFrameAnimator).
        public bool IsHiddenNow { get; private set; }

        // True while the bite itself is shown (read by SpriteFrameAnimator).
        public virtual bool IsBitingNow => false;

        // True while it plays and flaps its wings (see PenguinNPC).
        public virtual bool IsPlayingNow => false;

        // True when it got its invitation (see ShyNPC).
        public virtual bool HasLetter => false;

        protected void SetHidden(bool hidden)
        {
            IsHiddenNow = hidden;
            if (animator != null)
                animator.SetBool("IsHidden", hidden);

            if (animator == null && spriteRoot != null)
            {
                SpriteRenderer renderer = spriteRoot.GetComponent<SpriteRenderer>();
                if (renderer != null)
                {
                    Color color = renderer.color;
                    color.a = hidden ? 0.45f : 1f;
                    renderer.color = color;
                }
            }
        }

        protected void SetMovingAnimation(bool moving)
        {
            if (animator != null && data != null)
                animator.SetFloat("Speed", moving ? data.moveSpeed : 0f);
        }

        protected bool IsTrainVisible()
        {
            return trainVisible;
        }

        protected TrainRuntimeState Train => perception != null ? perception.Train : null;
    }
}
