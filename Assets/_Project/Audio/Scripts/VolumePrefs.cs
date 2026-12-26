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
        private const string MutedEnding = "Muted";

        public static float Load(string parameter)
        {
            return Mathf.Clamp(PlayerPrefs.GetFloat(parameter, DefaultValue), MinValue, 1f);
        }

        public static void Save(string parameter, float value)
        {
            PlayerPrefs.SetFloat(parameter, Mathf.Clamp(value, MinValue, 1f));
        }

        // The speaker button: silent, but the slider keeps its value for later.
        public static bool IsMuted(string parameter) => PlayerPrefs.GetInt(parameter + MutedEnding, 0) == 1;
        public static void SetMuted(string parameter, bool muted) => PlayerPrefs.SetInt(parameter + MutedEnding, muted ? 1 : 0);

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
            ApplySaved(mixer, MusicParameter);
            ApplySaved(mixer, SfxParameter);
        }

        public static void ApplySaved(AudioMixer mixer, string parameter)
        {
            Apply(mixer, parameter, IsMuted(parameter) ? MinValue : Load(parameter));
        }
    }
}
