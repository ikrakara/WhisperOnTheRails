using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace WhisperOnTheRails.Audio
{
    // One per slider in the Settings prefab (used in both the Main Menu and the Pause panel).
    // Shows the saved value when the panel opens; moving the slider changes the mixer at once and saves the value.
    // The speaker next to it switches the sound off and on again; moving the slider switches it on, too.
    [RequireComponent(typeof(Slider))]
    [DisallowMultipleComponent]
    public class VolumeSlider : MonoBehaviour
    {
        private enum Channel
        {
            Music,
            Sfx
        }

        [SerializeField, Tooltip("Audio/Mixer/MainMixer")]
        private AudioMixer mixer;
        [SerializeField]
        private Channel channel = Channel.Music;
        [SerializeField, Tooltip("Optional")] private Button speaker;
        [SerializeField] private Sprite speakerOn;
        [SerializeField] private Sprite speakerOff;
        [SerializeField, Tooltip("Pale while the sound is off")] private CanvasGroup look;

        private Slider slider;

        private string Parameter => channel == Channel.Music ? VolumePrefs.MusicParameter : VolumePrefs.SfxParameter;

        private void Awake()
        {
            slider = GetComponent<Slider>();
            slider.minValue = VolumePrefs.MinValue;
            slider.maxValue = 1f;
            if (mixer == null)
            {
                Debug.LogError($"[VolumeSlider] '{name}' has no AudioMixer assigned.", this);
            }
        }

        private void OnEnable()
        {
            // WithoutNotify: showing the saved value must not count as a change.
            slider.SetValueWithoutNotify(VolumePrefs.Load(Parameter));
            slider.onValueChanged.AddListener(OnValueChanged);
            if (speaker != null)
                speaker.onClick.AddListener(SwitchSound);
            Draw();
        }

        private void OnDisable()
        {
            slider.onValueChanged.RemoveListener(OnValueChanged);
            if (speaker != null)
                speaker.onClick.RemoveListener(SwitchSound);
            PlayerPrefs.Save();   // write to disk once when the panel closes, not on every slider step
        }

        private void OnValueChanged(float value)
        {
            VolumePrefs.SetMuted(Parameter, false);
            VolumePrefs.Save(Parameter, value);
            VolumePrefs.Apply(mixer, Parameter, value);
            Draw();
        }

        private void SwitchSound()
        {
            VolumePrefs.SetMuted(Parameter, !VolumePrefs.IsMuted(Parameter));
            VolumePrefs.ApplySaved(mixer, Parameter);
            Draw();
        }

        private void Draw()
        {
            if (speaker == null)
                return;
            bool on = !VolumePrefs.IsMuted(Parameter);
            speaker.image.sprite = on ? speakerOn : speakerOff;
            if (look != null)
                look.alpha = on ? 1f : 0.4f;
        }
    }
}
