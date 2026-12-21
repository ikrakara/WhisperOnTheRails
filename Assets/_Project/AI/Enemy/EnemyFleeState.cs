using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Retreats to Burrow after attack or to farthest FleePoint on horn, then resumes patrol.
    public sealed class EnemyFleeState : IState
    {
        private readonly EnemyNPC npc;
        private float fleeUntil;
        private bool hasFleeTarget;

        public EnemyFleeState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            Retarget();
        }

        public void Retarget()
        {
            fleeUntil = Time.time + npc.Data.fleeHideTime;
            Transform target = npc.FleeToHornPoint && npc.FleePoints != null && npc.CurrentTrain != null
                ? npc.FleePoints.GetFarthestFrom(npc.CurrentTrain.Position)
                : npc.BurrowTarget;

            hasFleeTarget = target != null && npc.SetMoveTarget(target);
            npc.SetMoving(hasFleeTarget);
            if (!hasFleeTarget)
                npc.ClearMovement();
            npc.ConsumeHornRequest();
        }

        public void Tick()
        {
            if (npc.HornRequested)
            {
                Retarget();
                return;
            }

            if (npc.Mover != null && npc.Mover.ConsumeStuck())
                Retarget();

            if (npc.ArrivedAtTarget)
                npc.SetMoving(false);

            if (Time.time >= fleeUntil && (!hasFleeTarget || npc.ArrivedAtTarget))
            {
                npc.ClearHornTarget();
                npc.ConsumeNoiseRequest(); // noises heard while fleeing are old news
                npc.ChangeToPatrol();
            }
        }

        public void Exit() { }
    }
}
