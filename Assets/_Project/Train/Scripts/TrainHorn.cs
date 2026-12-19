using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Train
{
    // Horn: raises OnHorn once per press and opens the horn noise window in TrainRuntimeState.
    [RequireComponent(typeof(TrainRuntimeState), typeof(TrainInput))]
    [DisallowMultipleComponent]
    public class TrainHorn : MonoBehaviour
    {
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnHorn")]
        private VoidEventChannel onHorn;

        private TrainRuntimeState state;
        private TrainInput input;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
            input = GetComponent<TrainInput>();
        }

        private void Update()
        {
            if (!input.HornPressed)
            {
                return;
            }

            state.SetHornActive(true);
            if (onHorn != null)
            {
                onHorn.Raise();
            }
        }
    }
}
