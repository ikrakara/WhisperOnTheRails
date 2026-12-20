using UnityEngine;
using UnityEngine.InputSystem;

namespace WhisperOnTheRails.Train
{
    // Reads the Train action map of the project-wide input actions. Other train scripts read input only from here.
    [DisallowMultipleComponent]
    public class TrainInput : MonoBehaviour
    {
        private InputAction throttle;
        private InputAction steer;
        private InputAction emergencyBrake;
        private InputAction jump;
        private InputAction horn;
        private InputAction interact;

        // -1 (brake) .. 1 (throttle)
        public float Throttle => throttle != null ? throttle.ReadValue<float>() : 0f;

        // -1 (left) .. 1 (right), used at junctions
        public float Steer => steer != null ? steer.ReadValue<float>() : 0f;

        // -1 or 1 on the frame a direction is pressed, otherwise 0
        public int SteerPressedDirection => WasPressed(steer) ? (Steer < 0f ? -1 : 1) : 0;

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
            steer = actions.FindAction("Train/Steer", true);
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
