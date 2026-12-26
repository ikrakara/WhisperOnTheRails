using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Walks the patrol waypoints via A* and looks around for a moment at each one,
    // until the player is seen, a noise is heard or the horn sounds.
    // When she has not met him for a while she follows his scent to where he was a moment ago.
    // A waypoint that cannot be reached (blocked cell, no path) is skipped, so Hazel never freezes.
    public sealed class EnemyPatrolState : IState
    {
        private const float RetryTime = 1f; // wait before trying again when no waypoint is reachable

        private readonly EnemyNPC npc;
        private bool walking;
        private float waitUntil;
        private float turnAt;

        public EnemyPatrolState(EnemyNPC owner)
        {
            npc = owner;
        }

        public void Enter()
        {
            if (npc.PlayerIsUnnoticed)
                WalkOn();
            else
                WalkToReachableWaypoint();
        }

        // The player is in a pit: she does not stand around, she goes away from him.
        private void WalkOn()
        {
            if (npc.WalkAwayFromPlayer())
            {
                walking = true;
                npc.SetMoving(true);
            }
            else
            {
                WalkToReachableWaypoint();
            }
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
                npc.LastSeenTime = Time.time;
                npc.ChangeToChase();
                return;
            }

            if (npc.HasNoiseToInvestigate)
            {
                npc.ChangeToInvestigate();
                return;
            }

            if (npc.WantsToFollowScent && npc.FollowScent())
            {
                walking = true;
                npc.SetMoving(true);
                return;
            }

            if (walking)
            {
                if (npc.ArrivedAtTarget && npc.PlayerIsUnnoticed)
                    WalkOn();
                else if (npc.ArrivedAtTarget)
                    LookAround();
                else if (npc.Mover != null && npc.Mover.ConsumeStuck())
                    WalkToNextWaypoint();
                return;
            }

            if (Time.time >= turnAt)
            {
                npc.TurnAround();
                turnAt = float.PositiveInfinity;
            }

            if (Time.time >= waitUntil)
                WalkToNextWaypoint();
        }

        public void Exit() { }

        private void WalkToNextWaypoint()
        {
            npc.AdvanceWaypoint();
            WalkToReachableWaypoint();
        }

        // Tries the current waypoint first, then the following ones, each at most once.
        private void WalkToReachableWaypoint()
        {
            for (int i = 0; i < npc.WaypointCount; i++)
            {
                if (npc.CurrentWaypoint != null && npc.WalkToWaypoint(npc.CurrentWaypoint.position))
                {
                    walking = true;
                    npc.SetMoving(true);
                    return;
                }
                npc.AdvanceWaypoint();
            }

            StandStill(RetryTime);
            turnAt = float.PositiveInfinity;
        }

        private void LookAround()
        {
            StandStill(npc.Data.patrolLookTime);
            turnAt = Time.time + npc.Data.patrolLookTime * 0.5f;
        }

        private void StandStill(float seconds)
        {
            walking = false;
            waitUntil = Time.time + seconds;
            npc.ClearMovement();
            npc.SetMoving(false);
        }
    }
}
