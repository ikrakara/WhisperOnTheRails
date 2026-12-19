using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Train
{
    // Calls IInteractable.Interact on any interactable trigger the train touches (acorn pickup).
    // The train does not need to know the object type.
    [RequireComponent(typeof(TrainRuntimeState))]
    [DisallowMultipleComponent]
    public class TrainInteractor : MonoBehaviour
    {
        private TrainRuntimeState state;

        private void Awake()
        {
            state = GetComponent<TrainRuntimeState>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            IInteractable interactable = other.GetComponentInParent<IInteractable>();
            if ((interactable as UnityEngine.Object) != null)
            {
                interactable.Interact(state);
            }
        }
    }
}
