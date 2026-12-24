using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A big icon seen only by the minimap camera. Follows a target. When its station has
    // got its letter it shows the done picture (a green tick), or hides if it has none.
    public sealed class MinimapMarker : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private StationId station;
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private bool pulse;
        [SerializeField, Tooltip("Shown after the delivery; empty = the icon goes away")] private Sprite donePicture;

        private Vector3 baseScale;

        private void Awake() => baseScale = transform.localScale;

        private void LateUpdate()
        {
            if (target != null)
                transform.position = new Vector3(target.position.x, target.position.y, 0f);
            if (icon != null)
            {
                bool done = station != null && station.IsDelivered;
                icon.enabled = !done || donePicture != null;
                if (done && donePicture != null)
                    icon.sprite = donePicture;
                if (pulse)
                    transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * 5f) * 0.15f);
            }
        }
    }
}
