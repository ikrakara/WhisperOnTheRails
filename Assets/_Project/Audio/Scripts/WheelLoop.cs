using UnityEngine;
using UnityEngine.Audio;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Audio
{
    // Looping wheel sound on the train. Pitch follows the plan: 0.8 + speed / max * 0.6.
    // A stopped train is silent. Paused with AudioSource.Pause() while the game is paused.
    [RequireComponent(typeof(TrainRuntimeState))]
    public class WheelLoop : MonoBehaviour
    {
        [SerializeField, Tooltip("Data/Train/TrainData; maxSpeed comes from here.")]
        private TrainData data;

        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnStateChanged")]
        private GameStateEventChannel onStateChanged;

        [SerializeField] private AudioClip loopClip;
        [SerializeField, Range(0f, 1f)] private float maxVolume = 0.4f;
        [SerializeField, Tooltip("Audio mixer group that controls the sound effects output.")]
        private AudioMixerGroup output;

        private TrainRuntimeState state;
        private AudioSource source;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
            source = gameObject.AddComponent<AudioSource>();
            source.clip = loopClip;
            source.loop = true;
            source.playOnAwake = false;
            source.volume = 0f;
            source.outputAudioMixerGroup = output;
        }

        private void Start()
        {
            if (loopClip != null) { source.Play(); }
        }

        private void OnEnable()
        {
            if (onStateChanged != null) { onStateChanged.Raised += HandleStateChanged; }
        }

        private void OnDisable()
        {
            if (onStateChanged != null) { onStateChanged.Raised -= HandleStateChanged; }
        }

        private void Update()
        {
            if (data == null || data.maxSpeed <= 0f) { return; }

            float t = Mathf.Clamp01(state.CurrentSpeed / data.maxSpeed);
            source.pitch = 0.8f + t * 0.6f;
            source.volume = t * maxVolume;
        }

        private void HandleStateChanged(GameState next)
        {
            switch (next)
            {
                case GameState.Paused:
                    source.Pause();
                    break;
                case GameState.Playing:
                    source.UnPause();
                    break;
                case GameState.LevelComplete:
                case GameState.Victory:
                case GameState.GameOver:
                    source.Stop();
                    break;
            }
        }
    }
}