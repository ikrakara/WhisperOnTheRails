using UnityEngine;
using UnityEngine.Audio;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Audio
{
    // Plays a sound effect when a game event is raised. It only listens to event channels,
    // so the train, delivery and pickup code do not know that audio exists.
    public class SfxPlayer : MonoBehaviour
    {
        [Header("Channels")]
        [SerializeField] private VoidEventChannel onHorn;
        [SerializeField] private VoidEventChannel onJump;
        [SerializeField] private VoidEventChannel onEmergencyBrake;
        [SerializeField] private VoidEventChannel onPickup;
        [SerializeField] private IntEventChannel onDamaged;
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private StationEventChannel onTrainStoppedAtStation;
        [SerializeField, Tooltip("Raised by Hazel at the start of the attack windup (contract-v3)")]
        private VoidEventChannel onNpcAttackStarted;

        [Header("Cues")]
        [SerializeField] private AudioCue horn;
        [SerializeField] private AudioCue jump;
        [SerializeField] private AudioCue brake;
        [SerializeField] private AudioCue pickup;
        [SerializeField] private AudioCue damage;
        [SerializeField] private AudioCue delivery;
        [SerializeField] private AudioCue bell;
        [SerializeField] private AudioCue squeak;

        [Header("Voices")]
        [SerializeField, Range(1, 8), Tooltip("Number of audio sources, i.e. how many sound effects can overlap.")]
        private int voiceCount = 4;

        [SerializeField, Tooltip("Audio mixer group that controls the sound effects output.")]
        private AudioMixerGroup output;

        private AudioSource[] voices;
        private int nextVoice;

        private void Awake()
        {
            voices = new AudioSource[voiceCount];
            for (int i = 0; i < voiceCount; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].outputAudioMixerGroup = output;
            }
        }

        private void OnEnable()
        {
            if (onHorn != null) { onHorn.Raised += PlayHorn; }
            if (onJump != null) { onJump.Raised += PlayJump; }
            if (onEmergencyBrake != null) { onEmergencyBrake.Raised += PlayBrake; }
            if (onPickup != null) { onPickup.Raised += PlayPickup; }
            if (onDamaged != null) { onDamaged.Raised += PlayDamage; }
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised += PlayDelivery; }
            if (onTrainStoppedAtStation != null) { onTrainStoppedAtStation.Raised += PlayBell; }
            if (onNpcAttackStarted != null) { onNpcAttackStarted.Raised += PlaySqueak; }
        }

        private void OnDisable()
        {
            if (onHorn != null) { onHorn.Raised -= PlayHorn; }
            if (onJump != null) { onJump.Raised -= PlayJump; }
            if (onEmergencyBrake != null) { onEmergencyBrake.Raised -= PlayBrake; }
            if (onPickup != null) { onPickup.Raised -= PlayPickup; }
            if (onDamaged != null) { onDamaged.Raised -= PlayDamage; }
            if (onDeliveryCompleted != null) { onDeliveryCompleted.Raised -= PlayDelivery; }
            if (onTrainStoppedAtStation != null) { onTrainStoppedAtStation.Raised -= PlayBell; }
            if (onNpcAttackStarted != null) { onNpcAttackStarted.Raised -= PlaySqueak; }
        }

        private void PlayHorn() { Play(horn); }
        private void PlayJump() { Play(jump); }
        private void PlayBrake() { Play(brake); }
        private void PlayPickup() { Play(pickup); }
        private void PlayDamage(int amount) { Play(damage); }
        private void PlayDelivery(int completed) { Play(delivery); }
        private void PlayBell(StationId station) { Play(bell); }
        private void PlaySqueak() { Play(squeak); }

        public void Play(AudioCue cue)
        {
            if (cue == null) { Debug.LogWarning("[SfxPlayer] cue is null"); return; }
            AudioClip clip = cue.PickClip();
            if (clip == null) { Debug.LogWarning($"[SfxPlayer] {cue.name} has no clips"); return; }

            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.pitch = cue.PickPitch();
            voice.PlayOneShot(clip, cue.Volume);
        }
    }
}