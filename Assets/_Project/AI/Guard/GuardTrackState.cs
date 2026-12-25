using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Fresh footprints! He holds his lamp up and follows them from print to print to the newest one.
    // Seeing the player or a thud next to him is more important. Where the trail ends he looks around.
    public sealed class GuardTrackState : IState
    {
        private const int Skip = 3;          // he does not stop at every print
        private const float GiveUpTime = 14f;
        private const float LookTime = 1.6f;

        private readonly GuardNPC npc;
        private Footprints.Print lastPrint;
        private float giveUpAt;
        private float lookUntil;
        private float restAngle;
        private bool looks;

        public GuardTrackState(GuardNPC owner) => npc = owner;

        public void Enter()
        {
            giveUpAt = Time.time + GiveUpTime;
            looks = false;
            npc.ShowAlarm(0.35f);
            lastPrint = npc.TrailStart;
            if (!npc.WalkTo(npc.TrailStart.Position))
                FollowNext();
        }

        public void Tick()
        {
            if (npc.SeesPlayer || npc.HearsPlayerBehind || npc.HasLure)
            {
                npc.ToSuspect();
                return;
            }
            if (looks)
            {
                npc.Look(restAngle + Mathf.Sin((lookUntil - Time.time) / LookTime * 2f * Mathf.PI) * 50f);
                if (Time.time >= lookUntil)
                    npc.ToPatrol();
                return;
            }
            if (Time.time >= giveUpAt)
                LookAround();
            else if (npc.ArrivedAtTarget || !npc.Mover.HasPath || npc.Mover.ConsumeStuck())
                FollowNext();
        }

        public void Exit() => npc.RestFromTrails();

        private void FollowNext()
        {
            while (Footprints.FindNext(lastPrint, Skip, out Footprints.Print next))
            {
                lastPrint = next;
                if (npc.WalkTo(next.Position))
                    return;
            }
            LookAround();
        }

        private void LookAround()
        {
            looks = true;
            lookUntil = Time.time + LookTime;
            restAngle = npc.LookAngle;
            npc.ClearMovement();
        }
    }
}
