using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // A lost little penguin in the snow (L2). It means no harm, but when Pip walks past it waddles after him
    // and leaves footprints, and the badger can read them (see Footprints and GuardTrackState).
    // A sneaking Pip is not noticed, and a snowball is more fun than Pip.
    public sealed class PenguinNPC : NPCBase
    {
        [Header("Penguin")]
        [SerializeField, Tooltip("Pip has to walk this close to be interesting")] private float noticeRange = 3.2f;
        [SerializeField, Tooltip("It stops this far behind him")] private float followDistance = 1.3f;
        [SerializeField, Tooltip("It loses him when he is farther away than this")] private float loseRange = 9f;
        [SerializeField, Tooltip("It gets tired of following after this many seconds")] private float followTime = 25f;
        [SerializeField, Tooltip("How far it hears a snowball land")] private float snowballRange = 7f;
        [SerializeField, Tooltip("Seconds it plays with a snowball")] private float playTime = 5f;
        [SerializeField, Tooltip("Afterwards it leaves Pip alone for a while")] private float boredTime = 9f;
        [SerializeField, Tooltip("How far it walks around its place")] private float strollRange = 1.6f;

        private PenguinIdleState idleState;
        private PenguinFollowState followState;
        private PenguinPlayState playState;
        private Vector2 home;
        private float boredUntil;

        public NPCData Data => data;
        public float FollowDistance => followDistance;
        public float FollowTime => followTime;
        public float PlayTime => playTime;
        public bool HasSnowball { get; private set; }
        public Vector2 SnowballPosition { get; private set; }
        public override bool IsPlayingNow => stateMachine.CurrentState == playState && playState.Plays;

        private float PlayerDistance => Train != null
            ? Vector2.Distance(transform.position, Train.Position) : float.PositiveInfinity;
        public bool LostPlayer => Train == null || Train.IsHidden || PlayerDistance > loseRange;
        public Vector2 PlayerPosition => Train != null ? Train.Position : (Vector2)transform.position;

        // It hears his steps like the others do: sneaking is too quiet for it.
        public bool NoticesPlayer => Time.time >= boredUntil && Train != null && !Train.IsHidden
            && PlayerDistance <= noticeRange && Train.CurrentSpeed > data.calmSneakSpeed;

        protected override void Awake()
        {
            if (grid == null) // it comes from a prefab
                foreach (NPCBase other in FindObjectsByType<NPCBase>(FindObjectsSortMode.None))
                    if (other != this && other.Grid != null)
                    {
                        BorrowSceneFrom(other);
                        break;
                    }
            base.Awake();
            home = transform.position;
            idleState = new PenguinIdleState(this);
            followState = new PenguinFollowState(this);
            playState = new PenguinPlayState(this);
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
            if (!ValidateBaseReferences())
            {
                enabled = false;
                return;
            }
            ChangeState(idleState);
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.AcornLand ||
                Vector2.Distance(noise.Position, transform.position) > snowballRange)
                return;
            HasSnowball = true;
            SnowballPosition = noise.Position;
        }

        public void ForgetSnowball() => HasSnowball = false;
        public void GetBored() => boredUntil = Time.time + boredTime;

        // The place itself can be blocked (a tree, water), then a cell next to it will do.
        public bool WaddleTo(Vector2 point)
        {
            Vector3Int cell = grid.WorldToCell(point);
            for (int ring = 0; ring <= 2; ring++)
                for (int x = -ring; x <= ring; x++)
                    for (int y = -ring; y <= ring; y++)
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == ring && grid.IsWalkable(cell + new Vector3Int(x, y, 0))
                            && SetDestination(grid.CellToWorld(cell + new Vector3Int(x, y, 0))))
                            return true;
            return false;
        }

        // A few steps around the place where it was last left alone.
        public bool Stroll() => WaddleTo(home + Random.insideUnitCircle * strollRange);
        public void StayHere() => home = transform.position;

        public void ToIdle() => ChangeState(idleState);
        public void ToFollow() => ChangeState(followState);
        public void ToPlay() => ChangeState(playState);
    }
}
