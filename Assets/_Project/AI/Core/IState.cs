namespace WhisperOnTheRails.AI
{
    // Contract for finite state machine states executed by an NPC.
    public interface IState
    {
        void Enter();
        void Tick();
        void Exit();
    }
}
