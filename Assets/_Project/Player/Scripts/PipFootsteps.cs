using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Plays a random footstep for every step (the clips depend on the ground), a soft breath on every
    // second running step, and a random whisper while Pip whispers.
    [RequireComponent(typeof(PipNoise))]
    public sealed class PipFootsteps : MonoBehaviour
    {
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] defaultSteps;
        [SerializeField] private AudioClip[] whisperClips;
        [SerializeField, Tooltip("Soft breath on every second running step")] private AudioClip breathClip;
        [SerializeField] private float sneakVolume = 0.35f;
        [SerializeField] private float walkVolume = 0.6f;
        [SerializeField] private float runVolume = 1f;
        [SerializeField] private float breathVolume = 0.3f;
        [SerializeField] private float whisperVolume = 0.5f;
        [SerializeField, Tooltip("Seconds between two whisper sounds, so they do not overlap")] private float whisperGap = 0.7f;

        private PipNoise noise;
        private int runSteps;
        private float nextWhisperSoundAt;

        private void Awake() => noise = GetComponent<PipNoise>();

        private void OnEnable()
        {
            noise.Stepped += OnStepped;
            noise.Whispered += OnWhispered;
        }

        private void OnDisable()
        {
            noise.Stepped -= OnStepped;
            noise.Whispered -= OnWhispered;
        }

        private void OnStepped(PipState state, GroundSurface surface)
        {
            AudioClip clip = surface != null ? surface.RandomFootstep() : null;
            if (clip == null && defaultSteps != null && defaultSteps.Length > 0)
                clip = defaultSteps[Random.Range(0, defaultSteps.Length)];
            if (clip == null || audioSource == null)
                return;

            float volume = state == PipState.Run ? runVolume : state == PipState.Sneak ? sneakVolume : walkVolume;
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.PlayOneShot(clip, volume);

            runSteps = state == PipState.Run ? runSteps + 1 : 0;
            if (breathClip != null && runSteps > 0 && runSteps % 2 == 0)
                audioSource.PlayOneShot(breathClip, breathVolume);
        }

        // One step of a small scene (getting on or off the train). The animals do not hear it.
        public void PlayStep() => OnStepped(PipState.Walk, null);

        private void OnWhispered()
        {
            if (audioSource == null || whisperClips == null || whisperClips.Length == 0 || Time.time < nextWhisperSoundAt)
                return;
            nextWhisperSoundAt = Time.time + whisperGap;
            audioSource.PlayOneShot(whisperClips[Random.Range(0, whisperClips.Length)], whisperVolume);
        }
    }
}
