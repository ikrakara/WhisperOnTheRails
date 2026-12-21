namespace WhisperOnTheRails.AI
{
    // Evaluates Hide, Approach and Idle transitions in priority order.
    public sealed class ShyAlertState : IState
    {
        private readonly ShyNPC npc;

        public ShyAlertState(ShyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            npc.SetMoving(false);
        }

        public void Tick()
        {
            npc.Listen();

            if (npc.ShouldHide)
                npc.ChangeStateToHide();
            else if (npc.ShouldApproach)
                npc.ChangeStateToApproach();
            else if (npc.ShouldForget)
                npc.ChangeStateToIdle();
        }

        public void Exit() { }
    }
}
