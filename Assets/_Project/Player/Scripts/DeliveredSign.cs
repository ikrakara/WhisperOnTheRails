using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The letter with a green tick over a mailbox: this house has got its invitation. The windows stay
    // lit, because a dark house means that nobody lives there.
    public sealed class DeliveredSign : MonoBehaviour
    {
        [SerializeField] private StationId station;
        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private float popTime = 0.35f;
        [SerializeField] private float bobHeight = 0.06f;

        private Vector3 home;
        private Vector3 size;
        private float shownAt = -1f; // not delivered yet

        private void Awake()
        {
            home = transform.localPosition;
            size = transform.localScale;
            picture.enabled = false;
        }

        private void Update()
        {
            if (!station.IsDelivered)
                return;
            if (shownAt < 0f)
            {
                shownAt = Time.time;
                picture.enabled = true;
            }
            float age = Time.time - shownAt;
            transform.localScale = size * Mathf.SmoothStep(0f, 1f, age / popTime);
            transform.localPosition = home + Vector3.up * (Mathf.Sin(age * 2.5f) * bobHeight);
        }
    }
}
