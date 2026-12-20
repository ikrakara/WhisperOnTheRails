using UnityEngine;
using UnityEngine.Audio;

namespace WhisperOnTheRails.Audio
{
    // Keeps the Music and SFX volume (0.0001..1) in PlayerPrefs and writes it to the AudioMixer in decibels.
    // Slider value 1 = 0 dB, 0.1 = -20 dB, 0.0001 = -80 dB (silent). Log10 makes the slider feel linear to the ear.
    public static class VolumePrefs
    {
        public const string MusicParameter = "MusicVolume";   // exposed parameter name in MainMixer
        public const string SfxParameter = "SfxVolume";       // exposed parameter name in MainMixer
        public const float MinValue = 0.0001f;                // Log10(0) is -infinity, so the slider never reaches 0
        public const float DefaultValue = 0.8f;

        public static float Load(string parameter)
        {
            return Mathf.Clamp(PlayerPrefs.GetFloat(parameter, DefaultValue), MinValue, 1f);
        }

        public static void Save(string parameter, float value)
        {
            PlayerPrefs.SetFloat(parameter, Mathf.Clamp(value, MinValue, 1f));
        }

        public static float ToDecibels(float value)
        {
            return Mathf.Log10(Mathf.Clamp(value, MinValue, 1f)) * 20f;
        }

        public static void Apply(AudioMixer mixer, string parameter, float value)
        {
            if (mixer == null)
            {
                return;
            }
            if (!mixer.SetFloat(parameter, ToDecibels(value)))
            {
                Debug.LogWarning($"[VolumePrefs] '{mixer.name}' has no exposed parameter '{parameter}'.", mixer);
            }
        }

        public static void ApplyAll(AudioMixer mixer)
        {
            Apply(mixer, MusicParameter, Load(MusicParameter));
            Apply(mixer, SfxParameter, Load(SfxParameter));
        }
    }
}
