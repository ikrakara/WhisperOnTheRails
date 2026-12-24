using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Paths to the nearest HidePoint, hides behind cover, and returns to Alert after silence timer.
    public sealed class ShyHideState : IState
    {
        private readonly ShyNPC npc;
        private bool reachedHidePoint;

        public ShyHideState(ShyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            reachedHidePoint = false;
            npc.SetHiddenState(false);
            npc.SetMoving(true);
            if (!npc.SetMoveTarget(npc.GetNearestHidePoint()))
                npc.ChangeStateToAlert();
        }

        public void Tick()
        {
            npc.Listen();
            if (npc.IsCalled)
            {
                npc.ChangeStateToAlert();
                return;
            }

            if (!reachedHidePoint && npc.ArrivedAtTarget)
            {
                reachedHidePoint = true;
                npc.SetHiddenState(true);
                npc.SetMoving(false);
            }

            if (!reachedHidePoint && npc.Mover != null && npc.Mover.ConsumeStuck())
            {
                if (!npc.RepathCurrentDestination())
                    npc.ChangeStateToAlert();
                return;
            }

            if (reachedHidePoint && Time.time - npc.LastScareTime >= npc.Data.hideSilenceTime)
            {
                npc.SetHiddenState(false);
                npc.ChangeStateToAlert();
            }
        }

        public void Exit()
        {
            npc.SetHiddenState(false);
        }
    }
}
