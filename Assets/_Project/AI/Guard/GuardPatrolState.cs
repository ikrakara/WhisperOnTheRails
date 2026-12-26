using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Walks his round. At every waypoint he stops and slowly swings the lantern left and right.
    public sealed class GuardPatrolState : IState
    {
        private const float SwingAngle = 55f;

        private readonly GuardNPC npc;
        private bool walking;
        private float stoppedAt;
        private float restAngle;

        public GuardPatrolState(GuardNPC owner) => npc = owner;

        public void Enter()
        {
            npc.ShowAlarm(0f);
            npc.SetRunning(false);
            Walk();
        }

        public void Tick()
        {
            if (npc.SeesPlayer || npc.HasLure)
            {
                npc.ToSuspect();
                return;
            }

            if (npc.FindsTrail())
            {
                npc.ToTrack();
                return;
            }

            if (walking)
            {
                if (npc.ArrivedAtTarget && npc.PlayerIsUnnoticed)
                    Walk();
                else if (npc.ArrivedAtTarget)
                    Stop();
                else if (npc.Mover.ConsumeStuck())
                    Walk();
                return;
            }

            float t = (Time.time - stoppedAt) / npc.Data.patrolLookTime;
            npc.Look(restAngle + Mathf.Sin(t * 2f * Mathf.PI) * SwingAngle);
            if (t >= 1f)
                Walk();
        }

        public void Exit() { }

        private void Walk()
        {
            // The player is in a pit: he does not stand around, he goes away from him.
            walking = (npc.PlayerIsUnnoticed && npc.WalkAwayFromPlayer()) || npc.WalkToNextWaypoint();
            if (!walking)
                Stop();
        }

        private void Stop()
        {
            walking = false;
            stoppedAt = Time.time;
            restAngle = npc.LookAngle;
            npc.ClearMovement();
        }
    }
}
