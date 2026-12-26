using UnityEngine;
using UnityEngine.Rendering.Universal;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // The badger, the night guard with a lantern. The opposite of Hazel: he is hard of hearing but
    // sees everything inside his cone of light. Sneak past behind his back, or throw something so he
    // looks there. When he catches the player he brings him back to the train. After the last letter that
    // would be a free ride home, so then he only whistles and the fox comes running.
    public sealed class GuardNPC : NPCBase
    {
        [Header("Guard")]
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Light2D lantern;
        [SerializeField, Tooltip("Seconds in the light before he is sure")] private float noticeTime = 0.45f;
        [SerializeField] private float chaseSpeed = 4.1f;
        [SerializeField] private float catchDistance = 0.8f;
        [SerializeField, Tooltip("He leaves the player alone for a while after a catch")] private float restTime = 6f;
        [SerializeField, Tooltip("Seconds he looks around at the place where he lost the player")] private float searchTime = 3f;
        [SerializeField, Tooltip("While he searches he notices the player this close, even behind his back")] private float searchRadius = 1.5f;
        [SerializeField, Tooltip("How far he hears a thrown acorn or snowball land")] private float acornDistance = 6f;
        [SerializeField, Tooltip("How near he has to be to see footprints in the snow")] private float trailDistance = 2.2f;
        [SerializeField, Tooltip("After a trail he walks his round again for a while")] private float trailRest = 8f;
        [SerializeField, Tooltip("After the last letter: how far away the fox hears his whistle")] private float whistleRadius = 45f;
        [SerializeField] private float turnSpeed = 220f;
        [SerializeField] private Color calmColor = new Color(1f, 0.86f, 0.5f);
        [SerializeField] private Color alarmColor = new Color(1f, 0.3f, 0.22f);
        [SerializeField] private VoidEventChannel onPlayerCaught;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip whistle;

        private const float LightEdge = 0.4f; // the light fades out at its edge, so it reaches a little farther than his eyes

        private static readonly Vector3[] Around =
            { Vector3.zero, Vector3.left, Vector3.right, Vector3.down, Vector3.up };

        private GuardPatrolState patrolState;
        private GuardSuspectState suspectState;
        private GuardChaseState chaseState;
        private GuardTrackState trackState;
        private GuardSearchState searchState;
        private Vector3 lastSeen; // where the player was when he saw him last
        private float nextTrailAt;
        private SpriteRenderer body;
        private GameStateManager game;
        private Vector3 lastPosition;
        private float lookAngle;       // where the light points now, degrees
        private float wantedAngle;
        private float restUntil;
        private int waypoint;
        private bool walkedOn; // since the player fell into the pit
        private bool comesBack;
        private Vector2 pitPlace;

        public NPCData Data => data;
        public float NoticeTime => noticeTime;
        public float SearchTime => searchTime;
        public bool SeesPlayer { get; private set; }
        public bool KeepsPlayerInView { get; private set; } // during a chase he may look past him for a moment
        public bool NoticesPlayerNearby { get; private set; }
        public bool HasLure { get; private set; }
        public Vector2 LurePosition { get; private set; }
        public bool CanCatch => Train != null && !Train.IsAirborne && !Train.IsHidden &&
            Vector2.Distance(transform.position, Train.Position) <= catchDistance;
        public float LookAngle => lookAngle;
        public override Vector2 LookDirection => Quaternion.Euler(0f, 0f, lookAngle) * Vector2.right; // along his light

        protected override void Awake()
        {
            base.Awake();
            patrolState = new GuardPatrolState(this);
            suspectState = new GuardSuspectState(this);
            chaseState = new GuardChaseState(this);
            trackState = new GuardTrackState(this);
            searchState = new GuardSearchState(this);
            body = spriteRoot != null ? spriteRoot.GetComponent<SpriteRenderer>() : null;
            lastPosition = transform.position;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            if (perception != null)
                perception.NoiseHeard += HandleNoise;
        }

        protected override void OnDisable()
        {
            if (perception != null)
                perception.NoiseHeard -= HandleNoise;
            base.OnDisable();
        }

        private void Start()
        {
            if (!ValidateBaseReferences() || lantern == null || waypoints == null || waypoints.Length == 0)
            {
                Debug.LogError("GuardNPC needs the base references, a lantern light and waypoints.", this);
                enabled = false;
                return;
            }
            lantern.pointLightOuterAngle = data.lanternAngle;
            lantern.pointLightInnerAngle = data.lanternAngle * 0.7f;
            lantern.pointLightOuterRadius = data.sightRange + LightEdge;
            lantern.pointLightInnerRadius = lantern.pointLightOuterRadius * 0.5f;
            game = FindFirstObjectByType<GameStateManager>();
            ChangeState(patrolState);
        }

        protected override void Update()
        {
            // The player fell into a pit: the guard loses him completely and walks on with his round, away from him.
            // When that moment is over he walks back to the place, if he had seen him before.
            if (!PlayerIsUnnoticed)
            {
                walkedOn = false;
                if (comesBack)
                {
                    comesBack = false;
                    lastSeen = pitPlace;
                    ToSearch();
                }
            }
            else if (!walkedOn || stateMachine.CurrentState != patrolState)
            {
                if (!walkedOn)
                {
                    pitPlace = Train.Position;
                    comesBack = SeesPlayer || stateMachine.CurrentState == chaseState || stateMachine.CurrentState == searchState;
                }
                walkedOn = true;
                waypoint = WaypointAwayFromPlayer(waypoints) - 1; // the patrol takes the next one
                if (stateMachine.CurrentState == patrolState)
                    patrolState.Enter();
                else
                    ToPatrol();
            }
            base.Update();
            Vector2 step = transform.position - lastPosition;
            lastPosition = transform.position;
            if (step.sqrMagnitude > 0.00001f && mover.HasPath)
                wantedAngle = Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg;
            lookAngle = Mathf.MoveTowardsAngle(lookAngle, wantedAngle, turnSpeed * Time.deltaTime);
            lantern.transform.rotation = Quaternion.Euler(0f, 0f, lookAngle - 90f);
            bool inView = Time.time >= restUntil && IsTrainVisible();
            KeepsPlayerInView = inView;
            SeesPlayer = inView && InCone(Train.Position);
            NoticesPlayerNearby = inView && Vector2.Distance(transform.position, Train.Position) <= searchRadius;
            if (SeesPlayer || (inView && stateMachine.CurrentState == chaseState))
                lastSeen = Train.Position;
        }

        private bool InCone(Vector2 point)
        {
            Vector2 to = point - (Vector2)transform.position;
            if (to.magnitude < catchDistance)
                return true; // he would bump into him
            float angle = Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg;
            return Mathf.Abs(Mathf.DeltaAngle(lookAngle, angle)) <= data.lanternAngle * 0.5f;
        }

        // Footsteps do not bother him, only things that land near him.
        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.AcornLand ||
                Vector2.Distance(noise.Position, transform.position) > acornDistance)
                return;
            HasLure = true;
            LurePosition = noise.Position;
        }

        public void ClearLure() => HasLure = false;

        public Footprints.Print TrailStart { get; private set; }

        // Does he see fresh footprints next to him?
        public bool FindsTrail()
        {
            if (PlayerIsUnnoticed || Time.time < nextTrailAt || Time.time < restUntil ||
                !Footprints.FindNear(transform.position, trailDistance, out Footprints.Print print))
                return false;
            TrailStart = print;
            return true;
        }

        public void RestFromTrails() => nextTrailAt = Time.time + trailRest;
        public bool WalkTo(Vector2 point) => SetDestination((Vector3)point);

        public void LookAt(Vector2 point)
        {
            Vector2 to = point - (Vector2)transform.position;
            Look(Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
        }

        public void Look(float angle)
        {
            wantedAngle = angle;
            if (body != null && Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)) > 0.3f)
                body.flipX = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
        }

        public bool WalkToNextWaypoint()
        {
            for (int i = 0; i < waypoints.Length; i++)
            {
                waypoint = (waypoint + 1) % waypoints.Length;
                if (waypoints[waypoint] != null && SetDestination(waypoints[waypoint]))
                    return true;
            }
            return false;
        }

        // The cell under the player may count as blocked (close to a tree), then a cell next to it will do.
        // In a bush he is gone: the guard only knows where he was before.
        // Is he on a stone in the water, then the guard runs to the bank next to him.
        public bool RunToPlayer()
        {
            Vector3 place = Train != null && Train.IsHidden ? lastSeen : PlayerPosition;
            return GoNear(place) || SetDestination(place, true);
        }
        public bool WalkToLastSeen() => GoNear(lastSeen);

        private bool GoNear(Vector3 point)
        {
            foreach (Vector3 offset in Around)
                if (SetDestination(point + offset))
                    return true;
            return false;
        }

        public void ShowAlarm(float amount) => lantern.color = Color.Lerp(calmColor, alarmColor, amount);

        public void SetRunning(bool running) =>
            mover.Configure(running ? chaseSpeed : data.moveSpeed, data.stuckTime, data.arriveDistance);

        public void Whistle()
        {
            if (audioSource != null && whistle != null)
                audioSource.PlayOneShot(whistle);
        }

        public void Catch()
        {
            restUntil = Time.time + restTime;
            if (game != null && game.AllDelivered)
                CallTheFox();
            else if (onPlayerCaught != null)
                onPlayerCaught.Raise();
            ToPatrol();
        }

        private void CallTheFox()
        {
            Whistle();
            if (perception.UsesNoise)
                perception.NoiseChannel.Raise(new NoiseEvent(PlayerPosition, whistleRadius, NoiseKind.OwlAlarm, gameObject));
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            if (data == null)
                return;
            Gizmos.color = SeesPlayer ? Color.green : calmColor;
            foreach (float side in new[] { -0.5f, 0.5f })
                Gizmos.DrawRay(transform.position, Quaternion.Euler(0f, 0f, lookAngle + side * data.lanternAngle) * Vector3.right * data.sightRange);
        }

        public Vector3 PlayerPosition => Train != null ? (Vector3)Train.Position : transform.position;
        public void ToPatrol() => ChangeState(patrolState);
        public void ToSuspect() => ChangeState(suspectState);
        public void ToChase() => ChangeState(chaseState);
        public void ToTrack() => ChangeState(trackState);
        public void ToSearch() => ChangeState(searchState);
    }
}
