using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Event channel with a StationId payload (train stopped at a station).
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Events/Station Event Channel", fileName = "StationEventChannel")]
    public class StationEventChannel : EventChannel<StationId>
    {
    }
}
