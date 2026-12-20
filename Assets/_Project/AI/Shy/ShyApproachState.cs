namespace WhisperOnTheRails.AI
{
    // Moves to the station ApproachPoint while allowing hide interruption or delivery completion.
    public sealed class ShyApproachState : IState
    {
        private readonly ShyNPC npc;
        private float trainGoneTime;

        public ShyApproachState(ShyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            trainGoneTime = 0f;
            npc.SetHiddenState(false);
            npc.SetMoving(true);
            if (!npc.SetMoveTarget(npc.ApproachTarget))
                npc.ChangeStateToAlert();
        }

        public void Tick()
        {
            if (npc.ShouldHide)
            {
                npc.ChangeStateToHide();
                return;
            }

            if (npc.IsDelivered)
            {
                npc.ReturnToWait();
                npc.ChangeStateToIdle();
                return;
            }

            trainGoneTime = npc.IsStoppedAtMyStation ? 0f : trainGoneTime + UnityEngine.Time.deltaTime;
            if (trainGoneTime >= npc.Data.approachGiveUpTime)
            {
                npc.WalkBackToWait();
                npc.ChangeStateToIdle();
                return;
            }

            if (npc.ArrivedAtTarget)
                npc.SetMoving(false);
            else if (npc.Mover != null && npc.Mover.ConsumeStuck())
            {
                if (!npc.RepathCurrentDestination())
                    npc.ChangeStateToAlert();
            }
        }

        public void Exit() { }
    }
}
