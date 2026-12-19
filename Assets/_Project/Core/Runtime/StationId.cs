using System;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Identity of one station (Station_1 ... Station_4) and the registry of its recipient NPC.
    // StationZone (train side) and the recipient (NPC side) point to the same asset and never to each other.
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Stations/Station Id", fileName = "Station_1")]
    public class StationId : ScriptableObject
    {
        [NonSerialized] private IStationRecipient recipient;
        [NonSerialized] private bool isDelivered;

        // Null when no recipient is registered or the registered one was destroyed.
        public IStationRecipient Recipient => (recipient as UnityEngine.Object) != null ? recipient : null;

        // Set by StationZone only: ResetDelivery in its OnEnable, MarkDelivered when the delivery completes.
        public bool IsDelivered => isDelivered;

        private void OnEnable()
        {
            // Start clean whenever the asset is loaded.
            recipient = null;
            isDelivered = false;
        }

        public void RegisterRecipient(IStationRecipient newRecipient)
        {
            if ((newRecipient as UnityEngine.Object) == null)
            {
                Debug.LogWarning($"[StationId] {name}: RegisterRecipient called with null; ignored.", this);
                return;
            }

            IStationRecipient oldRecipient = Recipient;
            if (oldRecipient != null && !ReferenceEquals(oldRecipient, newRecipient))
            {
                Component newComponent = newRecipient as Component;
                Component oldComponent = oldRecipient as Component;
                bool twoInOneScene = newComponent != null
                    && IsActive(oldComponent)
                    && oldComponent.gameObject.scene == newComponent.gameObject.scene;

                if (twoInOneScene)
                {
                    Debug.LogWarning($"[StationId] {name}: two recipients in scene '{newComponent.gameObject.scene.name}': '{oldComponent.name}' and '{newComponent.name}'. Using '{newComponent.name}'.", this);
                }
                else
                {
                    Debug.Log($"[StationId] {name}: old recipient replaced (scene transition).", this);
                }
            }

            recipient = newRecipient;
        }

        public void UnregisterRecipient(IStationRecipient leavingRecipient)
        {
            if (leavingRecipient != null && ReferenceEquals(recipient, leavingRecipient))
            {
                recipient = null;
            }
        }

        public void ResetDelivery()
        {
            isDelivered = false;
        }

        public void MarkDelivered()
        {
            isDelivered = true;
        }

        private static bool IsActive(Component component)
        {
            if (component == null)
            {
                return false;
            }

            Behaviour behaviour = component as Behaviour;
            return behaviour != null ? behaviour.isActiveAndEnabled : component.gameObject.activeInHierarchy;
        }
    }
}
