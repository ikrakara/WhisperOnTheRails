using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Pursues the train using periodic target-cell updates and transitions to Attack or Patrol.
    public sealed class EnemyChaseState : IState
    {
        private readonly EnemyNPC npc;
        private bool hasTarget;

        public EnemyChaseState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            npc.LastSeenTime = Time.time;
            npc.ForgetNoise();
            npc.NextChaseRefresh = 0f;
            hasTarget = false;
        }

        public void Tick()
        {
            if (npc.HornRequested)
            {
                npc.ChangeToFlee(true);
                return;
            }

            if (npc.AcornBreaksChase)
            {
                npc.ChangeToInvestigate();
                return;
            }

            if (npc.CanSeeTrainNow)
                npc.LastSeenTime = Time.time;

            if (npc.HasLostSight)
            {
                npc.ChangeToPatrol();
                return;
            }

            if (npc.CanAttack && npc.AttackReady)
            {
                npc.ChangeToAttack();
                return;
            }

            if (Time.time >= npc.NextChaseRefresh)
            {
                npc.NextChaseRefresh = Time.time + npc.Data.repathInterval;
                if (npc.FindChaseTarget(out Vector3 target))
                {
                    Vector3Int newCell = npc.Grid.WorldToCell(target);
                    if (!hasTarget || newCell != npc.Grid.WorldToCell(npc.TargetCell))
                        hasTarget = npc.SetMoveTarget(target);
                }
                else
                {
                    npc.ChangeToPatrol();
                    return;
                }
            }

            if (npc.Mover != null && npc.Mover.ConsumeStuck())
            {
                if (npc.FindChaseTarget(out Vector3 target))
                    hasTarget = npc.SetMoveTarget(target);
            }
        }

        public void Exit() { }
    }
}
