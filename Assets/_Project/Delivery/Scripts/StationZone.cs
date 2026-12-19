using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Delivery
{
    // Trigger zone of one station. Sets TrainRuntimeState.CurrentStation while the train is inside,
    // raises OnTrainStoppedAtStation once per stop (player feedback only) and completes the delivery
    // when the train is stopped here, the recipient is at the station and the player presses Interact.
    [RequireComponent(typeof(Collider2D))]
    public class StationZone : MonoBehaviour
    {
        [SerializeField] private StationId station;
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnTrainStoppedAtStation")]
        private StationEventChannel onTrainStoppedAtStation;
        [SerializeField, Tooltip("DeliveryTracker on the Rails prefab root")]
        private DeliveryTracker tracker;

        private TrainRuntimeState trainInside;
        private TrainInput trainInput;
        private bool stopReported;

        public StationId Station => station;
        public TrainRuntimeState TrainInside => trainInside;

        // True when pressing Interact would deliver right now (also used later for the on-screen prompt).
        public bool CanDeliver
        {
            get
            {
                if (station == null || station.IsDelivered || trainInside == null)
                {
                    return false;
                }
                IStationRecipient recipient = station.Recipient;
                return trainInside.CurrentStation == station
                    && trainInside.IsStopped
                    && recipient != null
                    && recipient.IsAtStation;
            }
        }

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
            if (tracker == null)
            {
                Debug.LogWarning($"[StationZone] '{name}' has no DeliveryTracker assigned; deliveries will not be counted.", this);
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
            trainInput = train.GetComponent<TrainInput>();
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
            trainInput = null;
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

            if (trainInput != null && trainInput.InteractPressed && CanDeliver)
            {
                Deliver();
            }
        }

        private void Deliver()
        {
            station.MarkDelivered();
            if (tracker != null)
            {
                tracker.ReportDelivery(station);
            }
        }
    }
}
