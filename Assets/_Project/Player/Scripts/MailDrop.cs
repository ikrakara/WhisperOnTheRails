using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;

namespace WhisperOnTheRails.Player
{
    // Makes delivering easy to understand: near a mailbox the screen says "Press E".
    // E makes Pip whisper softly for the shy recipient; when it arrives, the invitation is given.
    // Also tells the player for a moment that Hazel stole a letter.
    public sealed class MailDrop : MonoBehaviour
    {
        [SerializeField] private PipMotor motor;
        [SerializeField] private PipNoise noise;
        [SerializeField] private TrainRuntimeState state;
        [SerializeField] private LetterBag bag;
        [SerializeField] private StationZone[] stations;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private float callInterval = 0.8f;
        [SerializeField, Tooltip("Seconds of whispering before the letter is given anyway")] private float maxWait = 3f;
        [SerializeField, Tooltip("Seconds the stolen letter message stays")] private float stolenTime = 4f;

        private StationZone calling;
        private float nextCall;
        private float callStarted;
        private bool wasDown;
        private int lastStolen;
        private float stolenUntil;
        private string shownPrompt = ""; // what the prompt says now; null = hidden

        private void Update()
        {
            // Own edge detection: works whatever the Input System update mode is.
            bool down = (Keyboard.current != null && Keyboard.current.eKey.isPressed) ||
                        (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
            bool pressed = down && !wasDown;
            wasDown = down;

            int stolen = bag != null ? bag.Stolen : 0;
            if (stolen > lastStolen)
                stolenUntil = Time.time + stolenTime;
            lastStolen = stolen;

            StationZone zone = CurrentZone();
            if (zone == null)
            {
                calling = null;
                SetPrompt(stolen > 0 && Time.time < stolenUntil ? "Hazel stole a letter!" : null);
                return;
            }

            if (bag != null && bag.Carried <= 0)
            {
                calling = null;
                SetPrompt("No letter left!");
                return;
            }

            bool still = motor.State == PipState.Idle || motor.State == PipState.Whisper;

            if (calling != zone)
            {
                calling = null;
                SetPrompt("Press  E");
                if (pressed)
                {
                    calling = zone;
                    callStarted = Time.time;
                    nextCall = 0f;
                }
                return;
            }

            if (!still)
            {
                SetPrompt("Stand still, press  E");
                calling = null;
                return;
            }

            // Keep the AI's "Pip is stopped at this station" true while we wait.
            state.SetCurrentStation(zone.Station);
            if (zone.TryDeliverFor(state) || (Time.time - callStarted >= maxWait && zone.DeliverNow()))
            {
                calling = null;
                SetPrompt(null);
                return;
            }

            if (Time.time >= nextCall)
            {
                nextCall = Time.time + callInterval;
                noise.Whisper();
            }

            SetPrompt(null); // the noise rings and the sound show that Pip whispers
        }

        // The undelivered station whose zone Pip stands in (checked by position, not trigger events).
        private StationZone CurrentZone()
        {
            if (stations == null)
                return null;
            Vector2 p = transform.position;
            foreach (StationZone zone in stations)
            {
                if (zone == null || zone.Station == null || zone.Station.IsDelivered)
                    continue;
                var area = zone.GetComponent<Collider2D>();
                if (area != null && area.OverlapPoint(p))
                    return zone;
            }
            return null;
        }

        // Touches the UI only when the message changes, not every frame.
        private void SetPrompt(string text)
        {
            if (prompt == null || text == shownPrompt)
                return;
            shownPrompt = text;
            (promptRoot != null ? promptRoot : prompt.gameObject).SetActive(text != null);
            if (text != null)
                prompt.text = text;
        }
    }
}
