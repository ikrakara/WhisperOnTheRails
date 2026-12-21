namespace WhisperOnTheRails.AI
{
    // Waits at the station wait point until the train is heard or stopped at this station.
    public sealed class ShyIdleState : IState
    {
        private readonly ShyNPC npc;

        public ShyIdleState(ShyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            npc.SetMoving(false);
        }

        public void Tick()
        {
            if (npc.HasDelivered)
                return;

            npc.Listen();
            if (npc.HeardJustNow || npc.IsStoppedAtMyStation)
            {
                npc.MarkHeard();
                npc.ChangeStateToAlert();
            }
        }

        public void Exit() { }
    }
}
