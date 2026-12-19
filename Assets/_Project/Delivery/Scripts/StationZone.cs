using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Delivery
{
    // Trigger zone of one station. Sets TrainRuntimeState.CurrentStation while the train is inside and
    // raises OnTrainStoppedAtStation once each time the train comes to a stop inside (player feedback only).
    [RequireComponent(typeof(Collider2D))]
    public class StationZone : MonoBehaviour
    {
        [SerializeField] private StationId station;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnTrainStoppedAtStation")]
        private StationEventChannel onTrainStoppedAtStation;

        private TrainRuntimeState trainInside;
        private bool stopReported;

        public StationId Station => station;
        public TrainRuntimeState TrainInside => trainInside;

        private void OnEnable()
        {
            if (station != null)
            {
                station.ResetDelivery();
            }
        }

        private void Start()
        {
            if (station == null)
            {
                Debug.LogError($"[StationZone] '{name}' has no StationId assigned.", this);
            }
            else if (station.Recipient == null)
            {
                Debug.LogError($"[StationZone] {station.name} has no registered recipient.", this);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TrainRuntimeState train = other.GetComponentInParent<TrainRuntimeState>();
            if (train == null)
            {
                return;
            }

            trainInside = train;
            stopReported = false;
            train.SetCurrentStation(station);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            TrainRuntimeState train = other.GetComponentInParent<TrainRuntimeState>();
            if (train == null || train != trainInside)
            {
                return;
            }

            if (train.CurrentStation == station)
            {
                train.SetCurrentStation(null);
            }
            trainInside = null;
        }

        private void Update()
        {
            if (trainInside == null)
            {
                return;
            }

            if (!trainInside.IsStopped)
            {
                stopReported = false;
                return;
            }

            if (!stopReported)
            {
                stopReported = true;
                if (onTrainStoppedAtStation != null)
                {
                    onTrainStoppedAtStation.Raise(station);
                }
            }
        }
    }
}
