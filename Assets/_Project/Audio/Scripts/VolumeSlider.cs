using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

namespace WhisperOnTheRails.Audio
{
    // One per slider in the Settings prefab (used in both the Main Menu and the Pause panel).
    // Shows the saved value when the panel opens; moving the slider changes the mixer at once and saves the value.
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
        }

        private void OnDisable()
        {
            slider.onValueChanged.RemoveListener(OnValueChanged);
            PlayerPrefs.Save();   // write to disk once when the panel closes, not on every slider step
        }

        private void OnValueChanged(float value)
        {
            VolumePrefs.Save(Parameter, value);
            VolumePrefs.Apply(mixer, Parameter, value);
        }
    }
}
