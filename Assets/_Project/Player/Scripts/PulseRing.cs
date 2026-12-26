using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A ring that grows and fades, again and again: "look here" (the ticket on the minimap).
    public sealed class PulseRing : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer ring;
        [SerializeField, Tooltip("Rings per second")] private float beat = 0.9f;
        [SerializeField] private float smallest = 0.5f;
        [SerializeField] private float biggest = 1.3f;
        [SerializeField, Range(0f, 1f), Tooltip("Two rings with 0 and 0.5 follow each other")] private float start;

        private void Update()
        {
            float k = Mathf.Repeat(Time.time * beat + start, 1f);
            transform.localScale = Vector3.one * Mathf.Lerp(smallest, biggest, k);
            Color color = ring.color;
            color.a = 1f - k * k;
            ring.color = color;
        }
    }
}
