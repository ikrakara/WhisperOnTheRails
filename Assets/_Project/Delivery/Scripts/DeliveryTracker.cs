using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Delivery
{
    // Counts completed deliveries in this level and raises OnDeliveryCompleted with the new count.
    // Lives on the Rails prefab root, next to its StationZones.
    [DisallowMultipleComponent]
    public class DeliveryTracker : MonoBehaviour
    {
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnDeliveryCompleted")]
        private IntEventChannel onDeliveryCompleted;

        private int completed;

        public int Completed => completed;

        public void ReportDelivery(StationId station)
        {
            completed++;
            Debug.Log($"[DeliveryTracker] Delivered at {(station != null ? station.name : "unknown station")} ({completed} so far).", this);
            if (onDeliveryCompleted != null)
            {
                onDeliveryCompleted.Raise(completed);
            }
        }
    }
}
