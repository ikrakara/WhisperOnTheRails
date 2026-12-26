using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.Player
{
    // Makes delivering easy to understand: stand at a mailbox and press E (the key bar shows it).
    // E makes Pip whisper softly for the shy recipient; when it arrives, the invitation is given.
    // DeliverySpot draws the pins, the ring and the closer camera for it.
    public sealed class MailDrop : MonoBehaviour
    {
        [SerializeField] private PipMotor motor;
        [SerializeField] private PipNoise noise;
        [SerializeField] private TrainRuntimeState state;
        [SerializeField] private LetterBag bag;
        [SerializeField] private StationZone[] stations;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private GameObject promptRoot;
        [SerializeField, Tooltip("The prompt takes the place of the keys")] private KeyFooter footer;
        [SerializeField, Tooltip("The E key in front of the prompt")] private GameObject promptKey;
        [SerializeField] private float callInterval = 0.6f;
        [SerializeField, Tooltip("Seconds of whispering before the letter is given anyway")] private float maxWait = 1.5f;

        private StationZone calling;
        private float nextCall;
        private float callStarted;
        private bool wasDown;
        private string shownPrompt = ""; // what the prompt says now; null = hidden

        public StationZone Zone { get; private set; } // where he can give a letter now
        public bool IsCalling => calling != null;
        public StationZone JustDelivered { get; set; } // DeliverySpot takes it from here

        private void Update()
        {
            // Own edge detection: works whatever the Input System update mode is.
            bool down = (Keyboard.current != null && Keyboard.current.eKey.isPressed) ||
                        (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
            bool pressed = down && !wasDown;
            wasDown = down;
            if (Time.timeScale <= 0f)
                return; // pause menu or big map: the key is not for the mailbox

            StationZone zone = motor.Locked ? null : CurrentZone(); // not while he sits in a pit
            Zone = bag == null || bag.Carried > 0 ? zone : null;
            if (zone == null)
            {
                calling = null;
                SetPrompt(null);
                return;
            }

            if (bag != null && bag.Carried <= 0)
            {
                calling = null;
                SetPrompt(bag.Stolen > 0 ? "A fox has your letter! Look in her burrow." : "No letter left!");
                return;
            }

            if (zone.Station.Recipient != null && zone.Station.Recipient.IsScared)
            {
                calling = null;
                SetPrompt("Too dangerous! Lead the fox away.");
                return;
            }

            if (calling != zone)
            {
                calling = null;
                SetPrompt("Put the letter in the mailbox", true);
                if (pressed)
                {
                    calling = zone;
                    callStarted = Time.time;
                    nextCall = 0f;
                }
                return;
            }

            // One press is enough: he goes on calling until the letter is given, even if he moves a little.
            // Keep the AI's "Pip is stopped at this station" true while we wait.
            state.SetCurrentStation(zone.Station);
            if (zone.TryDeliverFor(state) || (Time.time - callStarted >= maxWait && zone.DeliverNow()))
            {
                JustDelivered = zone;
                calling = null;
                SetPrompt(null);
                return;
            }

            if (Time.time >= nextCall)
            {
                nextCall = Time.time + callInterval;
                noise.Whisper();
            }

            bool still = motor.State == PipState.Idle || motor.State == PipState.Whisper;
            SetPrompt(still ? null : "Stand still"); // the green ring and the sound show that Pip whispers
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
        private void SetPrompt(string text, bool withKey = false)
        {
            if (prompt == null || text == shownPrompt)
                return;
            shownPrompt = text;
            if (footer != null)
                footer.HasMessage(text != null);
            if (promptKey != null)
                promptKey.SetActive(withKey);
            (promptRoot != null ? promptRoot : prompt.gameObject).SetActive(text != null);
            if (text != null)
                prompt.text = text;
        }
    }
}
