using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Enemy NPC with Patrol, Chase, Attack and Flee states using A* and sight checks.
    public sealed class EnemyNPC : NPCBase
    {
        [SerializeField] private Transform[] patrolWaypoints;
        [SerializeField] private Burrow burrow;
        [SerializeField] private FleePointSet fleePointSet;
        [SerializeField] private VoidEventChannel onHorn;
        [SerializeField] private VoidEventChannel onNpcAttackStarted;

        private EnemyPatrolState patrolState;
        private EnemyChaseState chaseState;
        private EnemyAttackState attackState;
        private EnemyFleeState fleeState;

        private int waypointIndex;
        private float lastSeenTime;
        private float nextChaseRefresh;
        private float nextAttackAllowed;
        private bool hornRequested;
        private bool fleeToHornPoint;

        public NPCData Data => data;
        public int WaypointIndex => waypointIndex;
        public float LastSeenTime { get => lastSeenTime; set => lastSeenTime = value; }
        public float NextChaseRefresh { get => nextChaseRefresh; set => nextChaseRefresh = value; }
        public float NextAttackAllowed { get => nextAttackAllowed; set => nextAttackAllowed = value; }
        public bool HornRequested => hornRequested;
        public bool FleeToHornPoint => fleeToHornPoint;
        public Transform BurrowTarget => burrow != null ? burrow.transform : null;
        public FleePointSet FleePoints => fleePointSet;
        public bool CanAttack => Train != null && data != null &&
            Vector2.Distance(transform.position, Train.Position) <= data.attackRange;
        public bool CanSeeTrainNow => IsTrainVisible();
        public bool HasLostSight => data != null && (Time.time - lastSeenTime >= data.loseSightTime);
        public bool AttackReady => Time.time >= nextAttackAllowed;

        public Transform CurrentWaypoint =>
            patrolWaypoints != null && patrolWaypoints.Length > 0
                ? patrolWaypoints[waypointIndex] : null;

        public void AdvanceWaypoint()
        {
            if (patrolWaypoints == null || patrolWaypoints.Length == 0)
                return;
            waypointIndex = (waypointIndex + 1) % patrolWaypoints.Length;
        }

        protected override void Awake()
        {
            base.Awake();

            patrolState = new EnemyPatrolState(this);
            chaseState = new EnemyChaseState(this);
            attackState = new EnemyAttackState(this);
            fleeState = new EnemyFleeState(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (onHorn != null)
                onHorn.Raised += HandleHorn;
        }

        protected override void OnDisable()
        {
            if (onHorn != null)
                onHorn.Raised -= HandleHorn;
            base.OnDisable();
        }

        private void Start()
        {
            if (!ValidateBaseReferences())
            {
                enabled = false;
                return;
            }

            if (burrow == null || fleePointSet == null || fleePointSet.Points == null || fleePointSet.Points.Length == 0)
            {
                Debug.LogError("EnemyNPC requires Burrow and a non-empty FleePointSet.", this);
                enabled = false;
                return;
            }

            if (patrolWaypoints == null || patrolWaypoints.Length == 0)
            {
                Debug.LogError("EnemyNPC requires at least one patrol waypoint.", this);
                enabled = false;
                return;
            }

            for (int i = 0; i < patrolWaypoints.Length; i++)
            {
                if (patrolWaypoints[i] == null)
                {
                    Debug.LogError("EnemyNPC has null waypoint at index " + i + ".", this);
                    enabled = false;
                    return;
                }
            }

            ChangeState(hornRequested ? fleeState : patrolState);
        }

        private void HandleHorn()
        {
            hornRequested = true;
            fleeToHornPoint = true;
            if (stateMachine.CurrentState == null)
                return;

            if (stateMachine.CurrentState != fleeState)
                ChangeState(fleeState);
            else
                fleeState.Retarget();
        }

        public void ConsumeHornRequest() => hornRequested = false;
        public void ClearHornTarget() => fleeToHornPoint = false;
        public void ChangeToPatrol() => ChangeState(patrolState);
        public void ChangeToChase() => ChangeState(chaseState);
        public void ChangeToAttack() => ChangeState(attackState);

        public void ChangeToFlee(bool hornTarget)
        {
            fleeToHornPoint = hornTarget;
            ChangeState(fleeState);
        }

        public bool FindChaseTarget(out Vector3 target)
        {
            target = Vector3.zero;
            if (Train == null || data == null || grid == null || !grid.IsBuilt)
                return false;

            Vector3Int trainCell = grid.WorldToCell(Train.Position);
            for (int ring = 0; ring <= data.chaseSearchRings; ring++)
            {
                float bestDistSqr = float.MaxValue;
                bool found = false;

                for (int dx = -ring; dx <= ring; dx++)
                {
                    int dyAbs = ring - Mathf.Abs(dx);
                    Vector3Int top = new Vector3Int(trainCell.x + dx, trainCell.y + dyAbs, 0);
                    Vector3Int bottom = new Vector3Int(trainCell.x + dx, trainCell.y - dyAbs, 0);

                    EvaluateCell(top, ref found, ref bestDistSqr, ref target);
                    if (dyAbs != 0)
                        EvaluateCell(bottom, ref found, ref bestDistSqr, ref target);
                }

                if (found)
                    return true;
            }

            return false;
        }

        private void EvaluateCell(Vector3Int cell, ref bool found, ref float bestDistSqr, ref Vector3 target)
        {
            if (!grid.IsWalkable(cell))
                return;

            Vector3 world = grid.CellToWorld(cell);
            float distSqr = (world - transform.position).sqrMagnitude;
            if (distSqr < bestDistSqr)
            {
                bestDistSqr = distSqr;
                target = world;
                found = true;
            }
        }

        public void PlayAttackAnimation()
        {
            if (animator != null)
                animator.SetTrigger("Attack");
        }

        // Tells listeners (the attack squeak) that the windup has started (contract-v3).
        public void RaiseAttackStarted()
        {
            if (onNpcAttackStarted != null)
                onNpcAttackStarted.Raise();
        }

        public void TryDamageTrain()
        {
            TrainRuntimeState train = Train;
            if (train == null || data == null || train.IsAirborne || train.IsInvulnerable)
                return;

            if (Vector2.Distance(transform.position, train.Position) > data.attackRange)
                return;

            IDamageable damageable = train.Damageable;
            if ((damageable as UnityEngine.Object) != null)
                damageable.TakeDamage(data.damage);
        }

        public void SetAttackCooldown()
        {
            if (data != null)
                nextAttackAllowed = Time.time + data.attackCooldown;
        }
    }
}
