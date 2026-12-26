using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Lets the existing NPC AI treat Pip like the train, without changing the AI code:
    // - TrainRuntimeState.NoiseRadius = speed x noiseMultiplier, so Pip's noise radius is written as "speed"
    //   (with noiseMultiplier = 1 in Pip's TrainData). Standing still = 0 = "stopped" for deliveries.
    // - TrainRuntimeState.IsHidden = he hides in a bush; the NPCs cannot see him then (NPCPerception).
    //   He stays on the Train layer: a layer change would make the bush think that he had left it.
    [RequireComponent(typeof(TrainRuntimeState))]
    [RequireComponent(typeof(PipNoise))]
    [RequireComponent(typeof(PipHiding))]
    public sealed class PipAiBridge : MonoBehaviour
    {
        private TrainRuntimeState state;
        private PipNoise noise;
        private PipHiding hiding;
        private PipMotor motor;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
            noise = GetComponent<PipNoise>();
            hiding = GetComponent<PipHiding>();
            motor = GetComponent<PipMotor>();
        }

        private void Update()
        {
            state.SetSpeed(noise.SteadyRadius);
            // The AI cannot bite or catch Pip in the air, under water or while the guard carries him back.
            state.SetAirborne(motor.IsAirborne || motor.Locked);

            state.SetHidden(hiding.IsHidden);
            state.SetUnnoticed(hiding.IsUnnoticed);
        }
    }
}
