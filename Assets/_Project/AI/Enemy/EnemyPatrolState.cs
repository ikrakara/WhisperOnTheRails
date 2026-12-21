namespace WhisperOnTheRails.AI
{
    // Cycles patrol waypoints via A* until the player is seen, a noise is heard or the horn sounds.
    public sealed class EnemyPatrolState : IState
    {
        private readonly EnemyNPC npc;

        public EnemyPatrolState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            npc.SetMoving(true);
            if (npc.CurrentWaypoint == null || !npc.SetMoveTarget(npc.CurrentWaypoint))
                npc.SetMoving(false);
        }

        public void Tick()
        {
            if (npc.HornRequested)
            {
                npc.ChangeToFlee(true);
                return;
            }

            if (npc.CanSeeTrainNow && npc.FindChaseTarget(out _))
            {
                npc.LastSeenTime = UnityEngine.Time.time;
                npc.ChangeToChase();
                return;
            }

            if (npc.HasNoiseToInvestigate)
            {
                npc.ChangeToInvestigate();
                return;
            }

            if (npc.ArrivedAtTarget || (npc.Mover != null && npc.Mover.ConsumeStuck()))
            {
                npc.AdvanceWaypoint();
                if (npc.CurrentWaypoint != null)
                    npc.SetMoveTarget(npc.CurrentWaypoint);
                else
                    npc.SetMoving(false);
            }
        }

        public void Exit() { }
    }
}
