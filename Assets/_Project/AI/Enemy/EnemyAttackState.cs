using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Crouches (windup), bites (a landed bite also steals a letter), holds the lunge for a moment
    // and then flees to the burrow.
    public sealed class EnemyAttackState : IState
    {
        private readonly EnemyNPC npc;
        private float windupStartTime;
        private float fleeAt;
        private bool strikeEvaluated;

        public EnemyAttackState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            windupStartTime = Time.time;
            strikeEvaluated = false;
            npc.PlayAttackAnimation();
            npc.RaiseAttackStarted();
            npc.ClearMovement(); // stand still during the windup so the warning is readable
            npc.SetMoving(false);
        }

        public void Tick()
        {
            if (npc.HornRequested)
            {
                npc.ChangeToFlee(true);
                return;
            }

            if (strikeEvaluated)
            {
                if (Time.time >= fleeAt)
                    npc.ChangeToFlee(false);
                return;
            }

            if (Time.time - windupStartTime < npc.Data.attackWindup)
                return;

            if (npc.TryDamageTrain())
                npc.StealLetter();
            npc.SetAttackCooldown();
            strikeEvaluated = true;
            fleeAt = Time.time + npc.Data.attackLungeTime;
            npc.SetBiting(true);
            npc.LungeForward();
        }

        public void Exit()
        {
            npc.SetBiting(false);
        }
    }
}
