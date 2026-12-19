namespace WhisperOnTheRails.Core
{
    // A trigger object that acts on the train when the train touches it (for example the acorn pickup).
    public interface IInteractable
    {
        void Interact(TrainRuntimeState train);
    }
}
