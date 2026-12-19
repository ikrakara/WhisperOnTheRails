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
        private InputAction jump;
        private InputAction horn;
        private InputAction interact;

        // -1 (brake) .. 1 (throttle)
        public float Throttle => throttle != null ? throttle.ReadValue<float>() : 0f;

        public bool EmergencyBrakePressed => WasPressed(emergencyBrake);
        public bool JumpPressed => WasPressed(jump);
        public bool HornPressed => WasPressed(horn);
        public bool InteractPressed => WasPressed(interact);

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
            jump = actions.FindAction("Train/Jump", true);
            horn = actions.FindAction("Train/Horn", true);
            interact = actions.FindAction("Train/Interact", true);
        }

        private static bool WasPressed(InputAction action)
        {
            return action != null && action.WasPressedThisFrame();
        }
    }
}
