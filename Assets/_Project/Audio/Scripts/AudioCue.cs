using UnityEngine;

namespace WhisperOnTheRails.Audio
{
    
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Audio/Audio Cue", fileName = "AudioCue")]
    public class AudioCue : ScriptableObject
    {
        [SerializeField] private AudioClip[] clips;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0.5f, 1.5f)] private float minPitch = 0.95f;
        [SerializeField, Range(0.5f, 1.5f)] private float maxPitch = 1.05f;

        public float Volume => volume;

        public AudioClip PickClip()
        {
            if (clips == null || clips.Length == 0) { return null; }
            return clips[Random.Range(0, clips.Length)];
        }

        public float PickPitch()
        {
            return Random.Range(minPitch, maxPitch);
        }
    }
}