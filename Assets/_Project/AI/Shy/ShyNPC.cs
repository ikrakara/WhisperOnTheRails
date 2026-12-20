using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Friendly recipient NPC with Idle, Alert, Hide and Approach states tied to a StationId.
    public sealed class ShyNPC : NPCBase, IStationRecipient
    {
        [SerializeField] private StationId stationId;
        [SerializeField] private Transform waitPoint;
        [SerializeField] private HidePoint[] hidePoints;
        [SerializeField] private ApproachPoint approachPoint;
        [SerializeField] private VoidEventChannel onHorn;

        private ShyIdleState idleState;
        private ShyAlertState alertState;
        private ShyHideState hideState;
        private ShyApproachState approachState;

        private float lastHeardTime;
        private float lastHornTime = -100f;
        private bool delivered;

        public bool IsAtStation => approachPoint != null && data != null &&
            Vector2.Distance(transform.position, approachPoint.transform.position) <= data.arriveDistance;

        public StationId Station => stationId;
        public Transform WaitPoint => waitPoint;
        public HidePoint[] HidePoints => hidePoints;
        public Transform ApproachTarget => approachPoint != null ? approachPoint.transform : null;
        public float LastHeardTime { get => lastHeardTime; set => lastHeardTime = value; }
        public float LastHornTime => lastHornTime;
        public bool HasDelivered => delivered;
        public bool IsDelivered => stationId != null && stationId.IsDelivered;
        public NPCData Data => data;

        public IState IdleState => idleState;
        public IState AlertState => alertState;
        public IState HideState => hideState;
        public IState ApproachState => approachState;

        protected override void Awake()
        {
            base.Awake();
            idleState = new ShyIdleState(this);
            alertState = new ShyAlertState(this);
            hideState = new ShyHideState(this);
            approachState = new ShyApproachState(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (stationId != null)
                stationId.RegisterRecipient(this);
            if (onHorn != null)
                onHorn.Raised += HandleHorn;
        }

        protected override void OnDisable()
        {
            if (stationId != null)
                stationId.UnregisterRecipient(this);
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

            if (stationId == null || waitPoint == null || approachPoint == null)
            {
                Debug.LogError("ShyNPC requires StationId, waitPoint and approachPoint.", this);
                enabled = false;
                return;
            }

            if (hidePoints == null || hidePoints.Length == 0)
            {
                Debug.LogError("ShyNPC requires at least one HidePoint.", this);
                enabled = false;
                return;
            }

            if (Vector2.Distance(transform.position, waitPoint.position) > data.arriveDistance)
                SetDestination(waitPoint);

            ChangeState(idleState);
        }

        protected override void Update()
        {
            if (!delivered && stationId != null && stationId.IsDelivered)
            {
                ReturnToWait();
                ChangeStateToIdle();
            }

            base.Update();
        }

        private void HandleHorn()
        {
            if (delivered)
                return;

            lastHornTime = Time.time;
            lastHeardTime = Time.time;
            if (stateMachine.CurrentState != hideState)
                ChangeState(hideState);
        }

        public bool IsStoppedAtMyStation =>
            perception != null && perception.IsTrainStoppedAt(stationId);

        public bool HasRecentHorn =>
            data != null && (Time.time - lastHornTime < data.quietTimeBeforeApproach);

        public bool ShouldHide =>
            data != null &&
            ((IsTrainVisible() && Train != null && Train.CurrentSpeed > data.hideSpeedThreshold) || HasRecentHorn);

        public bool ShouldApproach =>
            data != null &&
            IsStoppedAtMyStation &&
            !HasRecentHorn;

        public bool ShouldForget =>
            data != null &&
            !IsStoppedAtMyStation &&
            (Time.time - lastHeardTime >= data.alertForgetTime);

        public void MarkHeard()
        {
            lastHeardTime = Time.time;
        }

        public Transform GetNearestHidePoint()
        {
            Transform best = null;
            float bestDistSqr = float.MaxValue;
            if (hidePoints == null)
                return null;

            foreach (HidePoint hp in hidePoints)
            {
                if (hp == null)
                    continue;

                float distSqr = (hp.transform.position - transform.position).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    best = hp.transform;
                }
            }

            return best;
        }

        public void WalkBackToWait()
        {
            SetHidden(false);
            if (waitPoint == null || !SetDestination(waitPoint))
                ClearMovement();
        }

        public void ReturnToWait()
        {
            delivered = true;
            SetHidden(false);
            if (waitPoint != null)
            {
                if (!SetDestination(waitPoint))
                    Debug.LogWarning("Recipient could not path back to waitPoint.", this);
            }
            else
            {
                ClearMovement();
            }
        }

        public void ChangeStateToIdle() => ChangeState(idleState);
        public void ChangeStateToAlert() => ChangeState(alertState);
        public void ChangeStateToHide() => ChangeState(hideState);
        public void ChangeStateToApproach() => ChangeState(approachState);
    }
}
