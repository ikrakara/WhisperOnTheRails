namespace WhisperOnTheRails.AI
{
    // Sleeps until any noise louder than a whisper reaches the owl.
    public sealed class OwlSleepState : IState
    {
        private readonly OwlNPC owl;

        public OwlSleepState(OwlNPC owner)
        {
            owl = owner;
        }

        public void Enter()
        {
            owl.ShowFrames(owl.SleepFrames);
            owl.ConsumeWoken(); // noises from before it fell asleep do not count
        }

        public void Tick()
        {
            if (owl.ConsumeWoken())
                owl.ToAwake();
        }

        public void Exit() { }
    }
}
