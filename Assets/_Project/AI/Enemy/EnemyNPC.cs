using System.Collections.Generic;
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
        [SerializeField, Tooltip("Raised when a bite lands and Hazel takes a letter.")]
        private VoidEventChannel onLetterStolen;
        [SerializeField, Tooltip("Letter shown over Hazel's head while she carries a stolen letter.")]
        private SpriteRenderer letterIcon;
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Tooltip("She barks when she has seen the player")] private AudioClip bark;
        private const float LetterHeight = 1.1f;
        private const float BarkPause = 4f;

        private EnemyPatrolState patrolState;
        private EnemyChaseState chaseState;
        private EnemyAttackState attackState;
        private EnemyFleeState fleeState;
        private EnemyInvestigateState investigateState;

        private int waypointIndex;
        private float lastSeenTime;
        private float nextChaseRefresh;
        private float nextBark;
        private float nextAttackAllowed;
        private bool hornRequested;
        private bool fleeToHornPoint;
        private bool noiseRequested;
        private float noiseRequestTime = -100f;
        private Vector2 noisePosition;
        private Vector2 lastKnownPlace; // of the player, during a chase
        private bool carryingLetter;
        private float acornFocusUntil;
        private bool biting;
        private float calmUntil;
        private int lettersAtHome; // when she brought the last one
        private readonly Queue<Vector2> scent = new Queue<Vector2>(); // the player's last places, one per second
        private float nextScentPlace;
        private float nextScentWalk;
        private const int ScentAge = 3;         // she smells where he was this many seconds ago
        private const float ScentRetry = 2f;
        private const int WaypointRings = 2;
        private bool wasLoud;            // the last noise she wants to check
        private float loudNoiseTime = -100f;
        private const float PitDistance = 10f; // about as far as the screen shows
        private bool playerFell;
        private bool comesBack;
        private Vector2 pitPlace;
        private bool walkedOn; // since he fell into the pit
        private Vector2 loudNoisePlace;

        private static readonly List<EnemyNPC> All = new List<EnemyNPC>();

        // The shy animals ask this. A fox that has just stolen a letter is content and scares nobody.
        public static bool IsAnyNear(Vector2 place, float distance)
        {
            foreach (EnemyNPC fox in All)
                if (!fox.IsCalm && Vector2.Distance(fox.transform.position, place) <= distance)
                    return true;
            return false;
        }

        public NPCData Data => data;
        public int WaypointIndex => waypointIndex;
        public float LastSeenTime { get => lastSeenTime; set => lastSeenTime = value; }
        public float NextChaseRefresh { get => nextChaseRefresh; set => nextChaseRefresh = value; }
        public float NextAttackAllowed { get => nextAttackAllowed; set => nextAttackAllowed = value; }
        public bool HornRequested => hornRequested;
        public bool FleeToHornPoint => fleeToHornPoint;
        public Transform BurrowTarget => burrow != null ? burrow.transform : null;
        public FleePointSet FleePoints => fleePointSet;
        public bool CanAttack => Train != null && data != null && !Train.IsHidden &&
            Vector2.Distance(transform.position, Train.Position) <= data.attackRange;
        public bool CanJumpAtPlayer => Train != null && !Train.IsHidden && CanSeeTrainNow && IsPlayerWithin(data.biteReach);
        // An acorn has her attention: she ignores the player's noises and sees only what is very close.
        public bool IsLured => Time.time < acornFocusUntil;
        public bool CanSeeTrainNow => IsTrainVisible() &&
            (IsCalm ? PlayerWalksUpToHer : !IsLured || PlayerIsVeryClose);
        // Right after a theft she is content and does not hunt the player for a moment: a chance to sneak to the
        // burrow. It is over when he walks right up to her, or soon after he took the letters back.
        public bool IsCalm => Time.time < calmUntil;
        private bool PlayerWalksUpToHer => Train != null && Train.CurrentSpeed > data.calmSneakSpeed &&
            Vector2.Distance(transform.position, Train.Position) <= data.calmSightRange;
        private bool PlayerIsVeryClose => Train != null &&
            Vector2.Distance(transform.position, Train.Position) <= data.luredSightRange;

        // A fresh acorn can also break off a chase, unless she is about to catch the player.
        public bool AcornBreaksChase => IsLured && HasNoiseToInvestigate && !PlayerIsVeryClose;
        public bool HasLostSight => data != null && (Time.time - lastSeenTime >= data.loseSightTime);
        public bool AttackReady => Time.time >= nextAttackAllowed;

        // A fresh noise Hazel should go and check (never Whisper, contract-v4).
        public bool HasNoiseToInvestigate =>
            noiseRequested && data != null && Time.time - noiseRequestTime <= data.noiseRequestLifetime;
        public Vector2 NoisePosition => noisePosition;
        public bool CarryingLetter => carryingLetter;
        public Burrow HomeBurrow => burrow;
        public override bool IsBitingNow => biting;
        // She keeps her eyes on the player while she crouches and bites.
        public override Vector2 LookDirection => (WaitsForPlayer || stateMachine.CurrentState == attackState) && Train != null
            ? (Vector2)Train.Position - (Vector2)transform.position
            : Vector2.zero;
        public int WaypointCount => patrolWaypoints != null ? patrolWaypoints.Length : 0;

        public Transform CurrentWaypoint =>
            patrolWaypoints != null && patrolWaypoints.Length > 0
                ? patrolWaypoints[waypointIndex] : null;

        // Goes to this place as if she had heard something there (FoxDen).
        public void LookAt(Vector2 place)
        {
            if (PlayerIsUnnoticed)
                return;
            noiseRequested = true;
            noiseRequestTime = Time.time;
            noisePosition = place;
            wasLoud = false;
        }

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
            investigateState = new EnemyInvestigateState(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            All.Add(this);
            if (onHorn != null)
                onHorn.Raised += HandleHorn;
            if (perception != null)
                perception.NoiseHeard += HandleNoise;
        }

        protected override void OnDisable()
        {
            All.Remove(this);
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

            ShowLetter(false);
            RestartScent();
            ChangeState(hornRequested ? fleeState : patrolState);
        }

        protected override void Update()
        {
            if (IsCalm && burrow != null && burrow.StoredLetters < lettersAtHome)
            {
                lettersAtHome = burrow.StoredLetters;
                calmUntil = Mathf.Min(calmUntil, Time.time + data.emptyBurrowTime); // hey, where are my letters?
            }
            WatchPit();
            RememberScent();
            base.Update();
        }

        // While he is in the pit she goes away. When that moment is over she walks back to the place where he fell in,
        // if she was after him or not far away.
        private void WatchPit()
        {
            if (PlayerIsUnnoticed)
            {
                if (!playerFell)
                {
                    playerFell = true;
                    pitPlace = Train.Position;
                    IState now = stateMachine.CurrentState;
                    comesBack = now == chaseState || now == attackState || now == investigateState ||
                        (!IsCalm && IsPlayerWithin(PitDistance));
                }
                ForgetPlayer();
                return;
            }
            if (!playerFell)
                return;
            playerFell = false;
            walkedOn = false;
            if (!comesBack || carryingLetter || IsLured)
                return;
            LookAt(pitPlace); // she walks there as to any other noise
        }

        // He fell into a pit: she loses him completely and walks on with her round, away from him.
        // With a letter in her mouth she still runs home, and an acorn keeps her attention.
        private void ForgetPlayer()
        {
            scent.Clear();
            RestartScent();
            loudNoiseTime = -100f;
            if (IsLured)
                return;
            noiseRequested = false;
            IState now = stateMachine.CurrentState;
            bool hunts = now == chaseState || now == attackState || now == investigateState;
            if (carryingLetter || (!hunts && (walkedOn || now != patrolState)))
                return;
            walkedOn = true;
            waypointIndex = WaypointAwayFromPlayer(patrolWaypoints);
            if (hunts)
                ChangeToPatrol();
            else
                patrolState.Enter(); // on her round already: only a new way
        }

        // A bush covers his scent, so hiding still helps.
        private void RememberScent()
        {
            if (Train == null || Train.IsHidden || Time.time < nextScentPlace)
                return;
            nextScentPlace = Time.time + 1f;
            scent.Enqueue(Train.Position);
            while (scent.Count > ScentAge)
                scent.Dequeue();
        }

        private void RestartScent() => nextScentWalk = Time.time + data.scentPause;
        public bool WantsToFollowScent => data.scentPause > 0f && !IsCalm && Time.time >= nextScentWalk && scent.Count > 0;

        // Only a walk to an old place of his, never a chase: she still has to see or hear him there.
        public bool FollowScent()
        {
            Vector2 place = scent.Peek();
            nextScentWalk = Time.time + ScentRetry;
            if (PlayerIsHidden || Vector2.Distance(transform.position, place) > data.scentRange ||
                !FindWalkableNear(place, data.chaseSearchRings, out Vector3 target) || !HasWayTo(target) || !SetDestination(target))
                return false;
            RestartScent();
            return true;
        }

        private bool HasWayTo(Vector3 target) =>
            AStarPathfinder.FindPath(grid, grid.WorldToCell(transform.position), grid.WorldToCell(target)) != null;

        // A waypoint under a rock or a tree: the free cell next to it will do.
        public bool WalkToWaypoint(Vector3 point) => SetDestination(point) ||
            (FindWalkableNear(point, WaypointRings, out Vector3 near) && SetDestination(near));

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

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind == NoiseKind.Whisper)
                return;

            // An acorn is a lure: until she has checked it, the player's own steps do not replace it.
            // The owl's alarm ends the lure.
            if (noise.Kind == NoiseKind.AcornLand)
                acornFocusUntil = Time.time + data.acornFocusTime;
            else if (noise.Kind == NoiseKind.OwlAlarm)
                EndLure();
            else if (IsLured)
                return;

            bool loud = noise.Kind != NoiseKind.AcornLand && noise.Radius >= data.loudNoiseRadius;
            if (loud)
            {
                loudNoiseTime = Time.time;
                loudNoisePlace = noise.Position;
                calmUntil = 0f; // too loud, even for a content fox
            }
            else if (IsCalm && noise.Kind != NoiseKind.AcornLand)
            {
                return;
            }

            wasLoud = loud;
            noiseRequested = true;
            noiseRequestTime = Time.time;
            noisePosition = noise.Position;
            EndSearch(); // a fresh noise is a better clue
        }

        public void ConsumeNoiseRequest() => noiseRequested = false;
        public bool LastNoiseWasLoud => wasLoud;

        // She heard him while she was running home: back to that place, the letter is safe now.
        public bool GoBackToLoudNoise()
        {
            if (Time.time - loudNoiseTime > data.loudNoiseMemory)
                return false;
            loudNoiseTime = -100f;
            calmUntil = 0f;
            LookAt(loudNoisePlace);
            wasLoud = true;
            ChangeToInvestigate();
            return true;
        }

        public void Run(bool running)
        {
            float speed = running && data.runSpeed > 0f ? data.runSpeed : data.moveSpeed;
            mover.Configure(speed, data.stuckTime, data.arriveDistance);
        }

        // Forgets the last noise and the acorn lure (Hazel has something better to do).
        public void ForgetNoise()
        {
            noiseRequested = false;
            EndLure();
        }

        public void EndLure() => acornFocusUntil = 0f;

        public void SetBiting(bool value) => biting = value;

        // Moves toward the player during the lunge, so the jump is visible.
        public void LungeForward()
        {
            if (Train != null)
                SetDestination((Vector3)Train.Position);
        }

        // Looks the other way while standing at a waypoint; SpriteFacing takes over when she walks.
        public void TurnAround()
        {
            SpriteRenderer body = spriteRoot != null ? spriteRoot.GetComponent<SpriteRenderer>() : null;
            if (body != null)
                body.flipX = !body.flipX;
        }

        public void ChangeToInvestigate() => ChangeState(investigateState);

        public bool IsPlayerWithin(float distance) =>
            Train != null && Vector2.Distance(transform.position, Train.Position) <= distance;

        public bool PlayerIsHidden => Train != null && Train.IsHidden;
        public bool WaitsForPlayer { get; set; } // she stands next to him and looks at him

        public void RememberPlayerPlace()
        {
            if (Train != null)
                lastKnownPlace = Train.Position;
        }

        // The player got away: she checks the place where she lost him, just like a noise, and then patrols again.
        public void SearchLastKnownPlace()
        {
            noiseRequested = true;
            noiseRequestTime = Time.time;
            noisePosition = lastKnownPlace;
            IsSearching = true;
            ChangeState(investigateState);
        }

        public bool IsSearching { get; private set; }
        public void EndSearch() => IsSearching = false;
        public void ConsumeHornRequest() => hornRequested = false;
        public void ClearHornTarget() => fleeToHornPoint = false;
        public void ChangeToPatrol() => ChangeState(patrolState);
        public void ChangeToChase()
        {
            calmUntil = 0f;
            Bark();
            RestartScent();
            ChangeState(chaseState);
        }

        public void Bark()
        {
            if (audioSource == null || bark == null || Time.time < nextBark)
                return;
            nextBark = Time.time + BarkPause;
            audioSource.PlayOneShot(bark);
        }

        public void ChangeToAttack() => ChangeState(attackState);

        public void ChangeToFlee(bool hornTarget)
        {
            RestartScent();
            fleeToHornPoint = hornTarget;
            ChangeState(fleeState);
        }

        public bool FindChaseTarget(out Vector3 target)
        {
            target = Vector3.zero;
            if (Train == null || data == null || grid == null || !grid.IsBuilt)
                return false;

            return FindWalkableNear(Train.Position, data.chaseSearchRings, out target);
        }

        // Closest walkable cell (to Hazel) around a point, searched ring by ring.
        public bool FindWalkableNear(Vector2 point, int rings, out Vector3 target)
        {
            target = Vector3.zero;
            if (data == null || grid == null || !grid.IsBuilt)
                return false;

            Vector3Int trainCell = grid.WorldToCell(point);
            for (int ring = 0; ring <= rings; ring++)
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

        public bool PlayerIsInTheAir => Train != null && Train.IsAirborne;

        // Returns true when the bite lands (not while he is carried away, in a pit or just hurt).
        public bool TryDamageTrain()
        {
            TrainRuntimeState train = Train;
            if (train == null || data == null || train.IsAirborne || train.IsInvulnerable)
                return false;

            IDamageable damageable = train.Damageable;
            if ((damageable as UnityEngine.Object) != null)
                damageable.TakeDamage(data.damage);
            return true;
        }

        // A landed bite takes one letter: it goes into the burrow at once (so the player can get it back
        // there), and Hazel shows it over her head until she reaches the burrow.
        public void StealLetter()
        {
            if (burrow == null)
                return;

            burrow.StoreLetter();
            carryingLetter = true;
            ShowLetter(true);
            if (onLetterStolen != null)
                onLetterStolen.Raise();
        }

        public void DropLetterAtBurrow()
        {
            if (carryingLetter)
            {
                calmUntil = Time.time + data.theftCalmTime;
                lettersAtHome = burrow != null ? burrow.StoredLetters : 0;
            }
            carryingLetter = false;
            ShowLetter(false);
        }

        private void ShowLetter(bool show)
        {
            if (letterIcon == null)
                return;
            letterIcon.enabled = show;
            letterIcon.transform.localPosition = new Vector3(0f, LetterHeight, 0f); // above her ears
        }

        // The bite missed: only a short rest, she does not let him go.
        public void SetShortCooldown() => nextAttackAllowed = Time.time + data.missedBiteRest;

        public void SetAttackCooldown()
        {
            if (data != null)
                nextAttackAllowed = Time.time + data.attackCooldown;
        }
    }
}
