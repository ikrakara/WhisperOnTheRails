using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.DebugTools
{
    // Fake station recipient (IStationRecipient) so delivery is built without Sema's NPCs.
    // Toggle IsAtStation with a key; after IsDelivered it leaves the station for the rest of the scene. Sandbox_Ikranur only.
    public class RecipientDummy : MonoBehaviour, IStationRecipient
    {
        [SerializeField] private StationId station;
        [SerializeField] private bool startAtStation = true;
        [SerializeField] private Key toggleKey = Key.R;

        private bool isAtStation;
        private bool deliveryHandled;

        public bool IsAtStation => isAtStation;
        public bool IsScared => false;

        private void OnEnable()
        {
            isAtStation = startAtStation;
            deliveryHandled = false;

            if (station == null)
            {
                Debug.LogError($"[RecipientDummy] '{name}' has no StationId assigned.", this);
                return;
            }
            station.RegisterRecipient(this);
        }

        private void OnDisable()
        {
            if (station != null)
            {
                station.UnregisterRecipient(this);
            }
        }

        private void Update()
        {
            if (station == null || deliveryHandled)
            {
                return;
            }

            // State is read every frame, the same way ShyNPC will read it.
            if (station.IsDelivered)
            {
                deliveryHandled = true;
                isAtStation = false;
                Debug.Log($"[RecipientDummy] {station.name} delivered; '{name}' walks back and ignores the train.", this);
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard[toggleKey].wasPressedThisFrame)
            {
                isAtStation = !isAtStation;
                Debug.Log($"[RecipientDummy] '{name}' IsAtStation = {isAtStation} ({station.name})", this);
            }
        }
    }
}
