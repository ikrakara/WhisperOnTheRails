using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // He lost the player, but he remembers where he saw him last: he walks there, swings the lantern around
    // and notices the player very close to him even outside the light. Then he goes back to his round.
    // A bush hides the player from him as always.
    public sealed class GuardSearchState : IState
    {
        private const float GiveUpTime = 8f; // the way there may be blocked
        private const float SwingAngle = 70f;

        private readonly GuardNPC npc;
        private float giveUpAt;
        private float lookUntil;
        private float restAngle;
        private bool looks;

        public GuardSearchState(GuardNPC owner) => npc = owner;

        public void Enter()
        {
            looks = false;
            giveUpAt = Time.time + GiveUpTime;
            npc.ShowAlarm(0.5f);
            if (!npc.WalkToLastSeen())
                LookAround();
        }

        public void Tick()
        {
            if (npc.SeesPlayer || npc.NoticesPlayerNearby || npc.HasLure)
            {
                npc.ToSuspect();
                return;
            }

            if (looks)
            {
                float t = (lookUntil - Time.time) / npc.SearchTime;
                npc.Look(restAngle + Mathf.Sin(t * 2f * Mathf.PI) * SwingAngle);
                if (Time.time >= lookUntil)
                    npc.ToPatrol();
                return;
            }

            if (npc.ArrivedAtTarget || Time.time >= giveUpAt)
                LookAround();
            else if (npc.Mover.ConsumeStuck() && !npc.WalkToLastSeen())
                LookAround();
        }

        public void Exit() { }

        private void LookAround()
        {
            looks = true;
            lookUntil = Time.time + npc.SearchTime;
            restAngle = npc.LookAngle;
            npc.ClearMovement();
        }
    }
}
