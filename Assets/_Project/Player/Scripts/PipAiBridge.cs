using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Lets the existing NPC AI treat Pip like the train, without changing the AI code:
    // - TrainRuntimeState.NoiseRadius = speed x noiseMultiplier, so Pip's noise radius is written as "speed"
    //   (with noiseMultiplier = 1 in Pip's TrainData). Standing still = 0 = "stopped" for deliveries.
    // - NPC sight rays only see the "Train" layer, so while Pip is hidden in a bush he moves to another layer.
    [RequireComponent(typeof(TrainRuntimeState))]
    [RequireComponent(typeof(PipNoise))]
    [RequireComponent(typeof(PipHiding))]
    public sealed class PipAiBridge : MonoBehaviour
    {
        [SerializeField] private string visibleLayer = "Train";
        [SerializeField] private string hiddenLayer = "Default";

        private TrainRuntimeState state;
        private PipNoise noise;
        private PipHiding hiding;
        private PipMotor motor;
        private int visibleLayerIndex;
        private int hiddenLayerIndex;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
            noise = GetComponent<PipNoise>();
            hiding = GetComponent<PipHiding>();
            motor = GetComponent<PipMotor>();
            visibleLayerIndex = LayerMask.NameToLayer(visibleLayer);
            hiddenLayerIndex = LayerMask.NameToLayer(hiddenLayer);
        }

        private void Update()
        {
            state.SetSpeed(noise.SteadyRadius);
            state.SetAirborne(motor.IsAirborne); // the AI cannot bite Pip in the air

            state.SetHidden(hiding.IsHidden);
            int layer = hiding.IsHidden ? hiddenLayerIndex : visibleLayerIndex;
            if (layer >= 0 && gameObject.layer != layer)
                gameObject.layer = layer;
        }
    }
}
