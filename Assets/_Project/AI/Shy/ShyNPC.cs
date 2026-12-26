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
        [SerializeField, Tooltip("A hunting fox this near makes it run to its bush")] private float foxScareDistance = 5f;

        private ShyIdleState idleState;
        private ShyAlertState alertState;
        private ShyHideState hideState;
        private ShyApproachState approachState;

        private float lastHeardTime = -100f;
        private float lastHornTime = -100f;
        private float lastScareTime = -100f;
        private float lastWhisperTime = -100f;
        private bool delivered;

        public bool IsAtStation => approachPoint != null && data != null &&
            Vector2.Distance(transform.position, approachPoint.transform.position) <= data.arriveDistance;

        public bool IsScared => !delivered && EnemyNPC.IsAnyNear(transform.position, foxScareDistance);

        public StationId Station => stationId;
        public Transform WaitPoint => waitPoint;
        public HidePoint[] HidePoints => hidePoints;
        public Transform ApproachTarget => approachPoint != null ? approachPoint.transform : null;
        public float LastHeardTime { get => lastHeardTime; set => lastHeardTime = value; }
        public float LastHornTime => lastHornTime;
        public bool HasDelivered => delivered;
        public override bool HasLetter => delivered;
        public bool IsDelivered => stationId != null && stationId.IsDelivered;
        public NPCData Data => data;
        // Standing still, they look at us.
        public override Vector2 LookDirection => Mover != null && Mover.HasPath ? Vector2.zero : Vector2.down;

        public IState IdleState => idleState;
        public IState AlertState => alertState;
        public IState HideState => hideState;
        public IState ApproachState => approachState;

        protected override void Awake()
        {
            base.Awake();
            if (mover != null)
                mover.StopsShort = false; // he has to stand at his mailbox, also when a penguin is there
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
            if (perception != null)
                perception.NoiseHeard += HandleNoise;
        }

        protected override void OnDisable()
        {
            if (stationId != null)
                stationId.UnregisterRecipient(this);
            if (onHorn != null)
                onHorn.Raised -= HandleHorn;
            if (perception != null)
                perception.NoiseHeard -= HandleNoise;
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

            if (IsScared && stateMachine.CurrentState != null)
            {
                lastScareTime = Time.time;
                if (stateMachine.CurrentState != hideState)
                    ChangeState(hideState);
            }

            base.Update();
        }

        private void HandleHorn()
        {
            if (delivered)
                return;

            lastHornTime = Time.time;
            lastHeardTime = Time.time;
            lastScareTime = Time.time;
            if (stateMachine.CurrentState != hideState)
                ChangeState(hideState);
        }

        // contract-v4: Run, Dash, AcornLand, OwlAlarm and a footstep closer than footstepScareDistance scare Mino;
        // a whisper lures it; any other noise only makes it alert.
        private void HandleNoise(NoiseEvent noise)
        {
            if (delivered || data == null)
                return;

            lastHeardTime = Time.time;
            if (noise.Kind == NoiseKind.Whisper)
            {
                lastWhisperTime = Time.time;
                lastScareTime = -100f; // a soft whisper calms him
                return;
            }

            if (!IsScary(noise))
                return;

            lastScareTime = Time.time;
            if (stateMachine.CurrentState != null && stateMachine.CurrentState != hideState)
                ChangeState(hideState);
        }

        private bool IsScary(NoiseEvent noise)
        {
            switch (noise.Kind)
            {
                case NoiseKind.Run:
                case NoiseKind.Dash:
                case NoiseKind.AcornLand:
                case NoiseKind.OwlAlarm:
                    return true;
                case NoiseKind.Footstep:
                    return Vector2.Distance(transform.position, noise.Position) < data.footstepScareDistance;
                default:
                    return false;
            }
        }

        public bool UsesNoise => perception != null && perception.UsesNoise;

        // Old mode only: polls the train's noise radius. In noise mode the events above do the work.
        public void Listen()
        {
            if (!UsesNoise && IsTrainHeard())
                MarkHeard();
        }

        // Pip whispers right now, and nothing has scared him since.
        public bool IsCalled => !IsScared && Time.time - lastWhisperTime < 0.5f && lastScareTime < lastWhisperTime;

        public bool HeardJustNow => Time.time - lastHeardTime < 0.5f;

        // Hiding ends after this much silence; in noise mode only scary noises count.
        public float LastScareTime => UsesNoise ? lastScareTime : lastHeardTime;

        public bool IsStoppedAtMyStation =>
            perception != null && perception.IsTrainStoppedAt(stationId);

        public bool HasRecentHorn =>
            data != null && (Time.time - lastHornTime < data.quietTimeBeforeApproach);

        // Noise mode never reads the player's speed (contract-v4).
        public bool ShouldHide =>
            data != null &&
            (HasRecentHorn ||
             (UsesNoise
                ? Time.time - lastScareTime < 0.25f
                : IsTrainVisible() && Train != null && Train.CurrentSpeed > data.hideSpeedThreshold));

        public bool ShouldApproach =>
            data != null &&
            IsStoppedAtMyStation &&
            !HasRecentHorn &&
            (!UsesNoise ||
             (Time.time - lastScareTime >= data.quietTimeBeforeApproach &&
              Time.time - lastWhisperTime <= data.whisperLureTime));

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
