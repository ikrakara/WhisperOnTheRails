using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Crouches (windup), bites (a landed bite also steals a letter), holds the lunge for a moment
    // and then flees to the burrow. When he got away in time, she goes on chasing him.
    // A hop is only for obstacles: it does not save him from the bite.
    public sealed class EnemyAttackState : IState
    {
        private readonly EnemyNPC npc;
        private float windupStartTime;
        private float fleeAt;
        private bool strikeEvaluated;
        private bool landed;
        private const float LongestHop = 0.6f;
        private bool biteStarted;
        private bool inReach;
        private float hopOverAt;

        public EnemyAttackState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            windupStartTime = Time.time;
            strikeEvaluated = false;
            landed = false;
            biteStarted = false;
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
                if (Time.time < fleeAt)
                    return;
                if (landed)
                    npc.ChangeToFlee(false);
                else
                    npc.ChangeToChase();
                return;
            }

            if (Time.time - windupStartTime < npc.Data.attackWindup)
                return;

            // She jumps at him. If he is in the air, the bite lands when his paws touch the ground.
            if (!biteStarted)
            {
                biteStarted = true;
                inReach = npc.IsPlayerWithin(npc.Data.biteReach);
                hopOverAt = Time.time + LongestHop;
                npc.SetBiting(true);
                npc.LungeForward();
            }
            if (inReach && npc.PlayerIsInTheAir && Time.time < hopOverAt)
                return;

            landed = inReach && npc.TryDamageTrain();
            if (landed)
            {
                npc.StealLetter();
                npc.SetAttackCooldown();
            }
            else
            {
                npc.SetShortCooldown();
            }
            strikeEvaluated = true;
            fleeAt = Time.time + npc.Data.attackLungeTime;
        }

        public void Exit()
        {
            npc.SetBiting(false);
        }
    }
}
