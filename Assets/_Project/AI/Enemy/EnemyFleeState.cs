using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Retreats to Burrow after attack or to farthest FleePoint on horn, then resumes patrol.
    public sealed class EnemyFleeState : IState
    {
        private const float BurrowReach = 1.7f; // from the place next to the burrow

        private readonly EnemyNPC npc;
        private float fleeUntil;
        private float giveUpAt;
        private bool hasFleeTarget;

        public EnemyFleeState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            Retarget();
        }

        // A new flee (enter or horn) restarts the hide timer.
        public void Retarget()
        {
            fleeUntil = Time.time + npc.Data.fleeHideTime;
            giveUpAt = fleeUntil + npc.Data.fleeHideTime * 2f; // never flee longer than this, even if stuck
            PickTarget();
        }

        // Used when stuck: a new path, but the timer keeps running, so Hazel cannot flee forever.
        private void PickTarget()
        {
            Transform target = npc.FleeToHornPoint && npc.FleePoints != null && npc.CurrentTrain != null
                ? npc.FleePoints.GetFarthestFrom(npc.CurrentTrain.Position)
                : npc.BurrowTarget;

            // Nobody walks over a burrow, so she goes to the free place next to it.
            hasFleeTarget = target != null && (npc.SetMoveTarget(target) || npc.SetMoveTargetNear(target.position));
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
                PickTarget();

            if (npc.ArrivedAtTarget)
            {
                npc.SetMoving(false);
                if (npc.CarryingLetter && npc.BurrowTarget != null &&
                    Vector2.Distance(npc.transform.position, npc.BurrowTarget.position) <= BurrowReach)
                    npc.DropLetterAtBurrow();
            }

            bool done = Time.time >= fleeUntil && (!hasFleeTarget || npc.ArrivedAtTarget);
            if (done || Time.time >= giveUpAt)
            {
                npc.ClearHornTarget();
                npc.DropLetterAtBurrow(); // the letter is already kept in the burrow
                npc.ForgetNoise(); // quiet noises heard while fleeing are old news
                if (!npc.GoBackToLoudNoise())
                    npc.ChangeToPatrol();
            }
        }

        public void Exit() { }
    }
}
