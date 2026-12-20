using UnityEngine;
using UnityEngine.Audio;

namespace WhisperOnTheRails.Audio
{
    // Sits on Managers in every scene (MainMenu, L1, L2). Applies the saved Music and SFX volume to the mixer
    // when the scene starts, so the setting holds even if no settings panel is ever opened.
    // Start, not Awake: AudioMixer.SetFloat has no effect when called in Awake.
    [DisallowMultipleComponent]
    public class VolumeApplier : MonoBehaviour
    {
        [SerializeField, Tooltip("Audio/Mixer/MainMixer")]
        private AudioMixer mixer;

        private void Start()
        {
            if (mixer == null)
            {
                Debug.LogError($"[VolumeApplier] '{name}' has no AudioMixer assigned.", this);
                return;
            }
            VolumePrefs.ApplyAll(mixer);
        }
    }
}
