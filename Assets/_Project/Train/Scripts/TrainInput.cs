using UnityEngine;
using UnityEngine.InputSystem;

namespace WhisperOnTheRails.Train
{
    // Reads the Train action map of the project-wide input actions. Other train scripts read input only from here.
    [DisallowMultipleComponent]
    public class TrainInput : MonoBehaviour
    {
        private InputAction throttle;
        private InputAction emergencyBrake;

        // -1 (brake) .. 1 (throttle)
        public float Throttle => throttle != null ? throttle.ReadValue<float>() : 0f;

        public bool EmergencyBrakePressed => emergencyBrake != null && emergencyBrake.WasPressedThisFrame();

        private void Awake()
        {
            InputActionAsset actions = InputSystem.actions;
            if (actions == null)
            {
                Debug.LogError("[TrainInput] No project-wide input actions assigned (Project Settings > Input System Package).", this);
                return;
            }

            throttle = actions.FindAction("Train/Throttle", true);
            emergencyBrake = actions.FindAction("Train/EmergencyBrake", true);
        }
    }
}
