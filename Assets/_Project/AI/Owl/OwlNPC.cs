using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Data;

namespace WhisperOnTheRails.AI
{
    // Owl on a branch: Sleep -> (hears a noise) -> Awake, looks around -> (sees the player) -> Alarm.
    // The alarm is a loud noise event at the player's position, so Hazel comes and Mino hides.
    // The owl never moves, so it needs no grid or mover.
    public sealed class OwlNPC : MonoBehaviour, INpcDebugSource
    {
        [SerializeField] private NPCData data;
        [SerializeField] private NPCPerception perception;
        [SerializeField] private NpcDebugRegistry debugRegistry;
        [SerializeField, Tooltip("Same OnNoise channel as the perception; the alarm screech is raised on it.")]
        private NoiseEventChannel onNoise;
        [SerializeField, Tooltip("Optional: for a sound or UI warning when the owl raises the alarm.")]
        private VoidEventChannel onOwlAlarm;

        [Header("Frames")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite[] sleepFrames;
        [SerializeField] private Sprite[] awakeFrames;
        [SerializeField] private Sprite[] alarmFrames;
        [SerializeField, Min(0.1f)] private float framesPerSecond = 3f;

        private readonly NPCStateMachine stateMachine = new NPCStateMachine();
        private static readonly List<Vector3> NoPath = new List<Vector3>();

        private OwlSleepState sleepState;
        private OwlAwakeState awakeState;
        private OwlAlarmState alarmState;
        private Sprite[] frames;
        private bool woken;

        public NPCData Data => data;
        public bool SeesPlayer { get; private set; }

        // INpcDebugSource (F1 overlay): sight circle only while awake.
        public string StateName => stateMachine.CurrentState != null ? stateMachine.CurrentState.GetType().Name : "None";
        public Vector3 DetectCenter => transform.position;
        public float DetectRadius => data != null && stateMachine.CurrentState != sleepState ? data.sightRange : 0f;
        public Vector3 RayEnd => perception != null ? perception.RayEnd : transform.position;
        public bool RayClear => perception != null && perception.RayClear;
        public IReadOnlyList<Vector3> Path => NoPath;
        public Vector3 TargetCell => transform.position;
        public bool RepathThisFrame => false;

        private void Awake()
        {
            if (perception == null)
                perception = GetComponent<NPCPerception>();
            if (body == null)
                body = GetComponentInChildren<SpriteRenderer>();

            sleepState = new OwlSleepState(this);
            awakeState = new OwlAwakeState(this);
            alarmState = new OwlAlarmState(this);
        }

        private void OnEnable()
        {
            if (debugRegistry != null)
                debugRegistry.Add(this);
            if (perception != null)
                perception.NoiseHeard += HandleNoise;
        }

        private void OnDisable()
        {
            stateMachine.Stop();
            if (debugRegistry != null)
                debugRegistry.Remove(this);
            if (perception != null)
                perception.NoiseHeard -= HandleNoise;
        }

        private void Start()
        {
            if (data == null || perception == null || !perception.HasTrainAnchor || !perception.UsesNoise)
            {
                Debug.LogError("OwlNPC needs NPCData and an NPCPerception with TrainAnchor and OnNoise.", this);
                enabled = false;
                return;
            }

            stateMachine.ChangeState(sleepState);
        }

        private void Update()
        {
            SeesPlayer = stateMachine.CurrentState != sleepState && perception.CanSeeTrain(data.sightRange);
            stateMachine.Tick();
            Animate();
        }

        // Whispers are too quiet to wake the owl.
        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.Whisper)
                woken = true;
        }

        public bool ConsumeWoken()
        {
            bool value = woken;
            woken = false;
            return value;
        }

        public void RaiseAlarm()
        {
            TrainRuntimeState player = perception.Train;
            if (onNoise != null && player != null)
                onNoise.Raise(new NoiseEvent(player.Position, data.owlAlarmRadius, NoiseKind.OwlAlarm, gameObject));
            if (onOwlAlarm != null)
                onOwlAlarm.Raise();
        }

        public void ToSleep() => stateMachine.ChangeState(sleepState);
        public void ToAwake() => stateMachine.ChangeState(awakeState);
        public void ToAlarm() => stateMachine.ChangeState(alarmState);

        public void ShowFrames(Sprite[] set) => frames = set;
        public Sprite[] SleepFrames => sleepFrames;
        public Sprite[] AwakeFrames => awakeFrames;
        public Sprite[] AlarmFrames => alarmFrames;

        private void Animate()
        {
            if (body == null || frames == null || frames.Length == 0)
                return;
            int index = Mathf.FloorToInt(Time.time * framesPerSecond) % frames.Length;
            if (frames[index] != null)
                body.sprite = frames[index];
        }
    }
}
