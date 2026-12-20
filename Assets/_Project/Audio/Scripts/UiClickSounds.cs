using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace WhisperOnTheRails.Audio
{
    // Sits on a UI Canvas and plays the click cue whenever any button under it is pressed
    // (menu buttons and all panel buttons, also the ones in panels that start hidden).
    // Buttons do not know about audio; this component only adds a listener to them.
    [DisallowMultipleComponent]
    public class UiClickSounds : MonoBehaviour
    {
        [SerializeField, Tooltip("Audio/Cues/Cue_UiClick")]
        private AudioCue click;
        [SerializeField, Tooltip("Audio mixer group SFX, so the SFX slider controls the clicks too.")]
        private AudioMixerGroup output;

        private AudioSource source;
        private Button[] buttons;

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            buttons = GetComponentsInChildren<Button>(true);   // true: include buttons in hidden panels
        }

        private void OnEnable()
        {
            foreach (Button button in buttons)
            {
                button.onClick.AddListener(PlayClick);
            }
        }

        private void OnDisable()
        {
            foreach (Button button in buttons)
            {
                if (button != null)
                {
                    button.onClick.RemoveListener(PlayClick);
                }
            }
        }

        private void PlayClick()
        {
            if (click == null)
            {
                return;
            }
            AudioClip clip = click.PickClip();
            if (clip == null)
            {
                return;
            }
            source.pitch = click.PickPitch();
            source.PlayOneShot(clip, click.Volume);
        }
    }
}
