using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Interactables
{
    // Acorn pickup (IInteractable). Collected once: the collider turns off, OnPickup is raised
    // (the timer adds bonus time, effects and audio react), then the object is destroyed.
    [RequireComponent(typeof(Collider2D))]
    public class AcornPickup : MonoBehaviour, IInteractable
    {
        [SerializeField, Tooltip("Core/SharedAssets/Channels/OnPickup")]
        private VoidEventChannel onPickup;

        private bool collected;

        public void Interact(TrainRuntimeState train)
        {
            if (collected)
            {
                return;
            }
            collected = true;

            GetComponent<Collider2D>().enabled = false;
            if (onPickup != null)
            {
                onPickup.Raise();
            }
            Destroy(gameObject);
        }
    }
}
