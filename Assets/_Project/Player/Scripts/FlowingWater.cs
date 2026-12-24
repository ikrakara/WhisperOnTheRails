using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Lets a piece of water move: it shows its pictures one after the other.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FlowingWater : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 6f;

        private SpriteRenderer picture;

        private void Awake() => picture = GetComponent<SpriteRenderer>();

        private void Update()
        {
            if (frames.Length > 0)
                picture.sprite = frames[Mathf.FloorToInt(Time.time * framesPerSecond) % frames.Length];
        }
    }
}
