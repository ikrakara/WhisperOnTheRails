namespace WhisperOnTheRails.AI
{
    // Manages state transitions and updates the currently active NPC state.
    public sealed class NPCStateMachine
    {
        public IState CurrentState { get; private set; }

        public void ChangeState(IState nextState)
        {
            if (nextState == null || CurrentState == nextState)
                return;

            CurrentState?.Exit();
            CurrentState = nextState;
            CurrentState.Enter();
        }

        public void Tick()
        {
            CurrentState?.Tick();
        }

        public void Stop()
        {
            if (CurrentState == null)
                return;

            CurrentState.Exit();
            CurrentState = null;
        }
    }
}
