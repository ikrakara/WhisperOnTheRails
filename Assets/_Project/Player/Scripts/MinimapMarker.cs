using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A big icon seen only by the minimap camera. Follows a target; hides when its station is delivered.
    public sealed class MinimapMarker : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private StationId station;
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private bool pulse;

        private void LateUpdate()
        {
            if (target != null)
                transform.position = new Vector3(target.position.x, target.position.y, 0f);
            if (icon != null)
            {
                icon.enabled = station == null || !station.IsDelivered;
                if (pulse)
                    transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 5f) * 0.15f);
            }
        }
    }
}
