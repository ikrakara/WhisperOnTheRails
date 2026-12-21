using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Plays a footstep sound for every step (the clip depends on the ground)
    // and a soft "shh" while Pip whispers.
    [RequireComponent(typeof(PipNoise))]
    public sealed class PipFootsteps : MonoBehaviour
    {
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] defaultSteps;
        [SerializeField] private AudioClip whisperClip;
        [SerializeField] private float sneakVolume = 0.35f;
        [SerializeField] private float walkVolume = 0.6f;
        [SerializeField] private float runVolume = 1f;

        private PipNoise noise;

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
        }

        private void OnWhispered()
        {
            if (audioSource != null && whisperClip != null)
                audioSource.PlayOneShot(whisperClip, 0.5f);
        }
    }
}
