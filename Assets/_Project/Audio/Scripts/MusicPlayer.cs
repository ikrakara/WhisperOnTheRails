using UnityEngine;
using UnityEngine.Audio;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Audio
{
    // Background music for one scene. Keeps playing while paused (as the plan requires)
    // and plays a short jingle when the level ends.
    public class MusicPlayer : MonoBehaviour
    {
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnStateChanged; leave empty in the main menu.")]
        private GameStateEventChannel onStateChanged;

        [SerializeField] private AudioClip music;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
        [SerializeField] private AudioCue victoryJingle;
        [SerializeField] private AudioCue gameOverJingle;
        [SerializeField, Tooltip("Audio mixer group that controls the music output.")]
        private AudioMixerGroup output;

        private AudioSource musicSource;
        private AudioSource jingleSource;

        private void Awake()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.volume = musicVolume;
            musicSource.outputAudioMixerGroup = output;

            jingleSource = gameObject.AddComponent<AudioSource>();
            jingleSource.playOnAwake = false;
            jingleSource.outputAudioMixerGroup = output;
        }

        private void Start()
        {
            if (music != null) { musicSource.Play(); }
        }

        private void OnEnable()
        {
            if (onStateChanged != null) { onStateChanged.Raised += HandleStateChanged; }
        }

        private void OnDisable()
        {
            if (onStateChanged != null) { onStateChanged.Raised -= HandleStateChanged; }
        }

        private void HandleStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.LevelComplete:
                case GameState.Victory:
                    EndWith(victoryJingle);
                    break;
                case GameState.GameOver:
                    EndWith(gameOverJingle);
                    break;
            }
        }

        private void EndWith(AudioCue jingle)
        {
            musicSource.Stop();
            if (jingle == null) { return; }

            AudioClip clip = jingle.PickClip();
            if (clip == null) { return; }

            jingleSource.pitch = jingle.PickPitch();
            jingleSource.PlayOneShot(clip, jingle.Volume);
        }
    }
}