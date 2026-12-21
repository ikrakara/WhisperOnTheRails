using UnityEngine;
using UnityEngine.InputSystem;

namespace WhisperOnTheRails.Player
{
    // Reads Pip's controls from keyboard and gamepad (Input System).
    // Other Pip scripts only read the properties here, never the devices.
    public sealed class PipInput : MonoBehaviour
    {
        private InputAction move;
        private InputAction run;
        private InputAction sneak;
        private InputAction dash;
        private InputAction hop;
        private InputAction whisper;
        private InputAction throwAcorn;
        private InputAction interact;

        public Vector2 Move { get; private set; }
        public bool RunHeld => run.IsPressed();
        public bool SneakHeld => sneak.IsPressed();
        public bool WhisperHeld => whisper.IsPressed();
        public bool DashPressed => dash.WasPressedThisFrame();
        public bool HopPressed => hop.WasPressedThisFrame();
        public bool ThrowPressed => throwAcorn.WasPressedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();

        private void Awake()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            run = Button("Run", "<Keyboard>/leftShift", "<Gamepad>/rightTrigger");
            sneak = Button("Sneak", "<Keyboard>/c", "<Gamepad>/leftTrigger");
            hop = Button("Hop", "<Keyboard>/space", "<Gamepad>/buttonSouth");
            dash = Button("Dash", "<Keyboard>/leftCtrl", "<Gamepad>/buttonEast");
            whisper = Button("Whisper", "<Keyboard>/f", "<Gamepad>/buttonNorth");
            throwAcorn = Button("Throw", "<Keyboard>/q", "<Gamepad>/rightShoulder");
            interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonWest");
        }

        private static InputAction Button(string name, string keyboard, string gamepad)
        {
            var action = new InputAction(name, InputActionType.Button);
            action.AddBinding(keyboard);
            action.AddBinding(gamepad);
            return action;
        }

        private void OnEnable()
        {
            move.Enable(); run.Enable(); sneak.Enable(); dash.Enable(); hop.Enable();
            whisper.Enable(); throwAcorn.Enable(); interact.Enable();
        }

        private void OnDisable()
        {
            move.Disable(); run.Disable(); sneak.Disable(); dash.Disable(); hop.Disable();
            whisper.Disable(); throwAcorn.Disable(); interact.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose(); run.Dispose(); sneak.Dispose(); dash.Dispose(); hop.Dispose();
            whisper.Dispose(); throwAcorn.Dispose(); interact.Dispose();
        }

        // Where an acorn should land: the mouse position, or the right stick direction, or null (use facing).
        public Vector2? AimPoint(Vector2 origin, float maxDistance)
        {
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.25f)
                    return origin + stick.normalized * maxDistance;
            }
            Mouse mouse = Mouse.current;
            Camera cam = Camera.main;
            if (mouse == null || cam == null)
                return null;
            Vector2 point = cam.ScreenToWorldPoint(mouse.position.ReadValue());
            return origin + Vector2.ClampMagnitude(point - origin, maxDistance);
        }

        private void Update()
        {
            // Clamp so diagonal keys are not faster than straight ones.
            Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        }
    }
}
