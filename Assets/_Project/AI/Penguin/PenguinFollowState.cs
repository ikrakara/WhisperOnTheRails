using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Waddles after Pip until a snowball lands, it loses him or it gets tired.
    public sealed class PenguinFollowState : IState
    {
        private readonly PenguinNPC npc;
        private float tiredAt;
        private float nextPath;

        public PenguinFollowState(PenguinNPC owner) => npc = owner;

        public void Enter()
        {
            tiredAt = Time.time + npc.FollowTime;
            nextPath = 0f;
        }

        public void Tick()
        {
            if (npc.HasSnowball)
            {
                npc.ToPlay();
                return;
            }
            if (npc.LostPlayer || Time.time >= tiredAt)
            {
                npc.GetBored();
                npc.ToIdle();
                return;
            }
            if (Vector2.Distance(npc.transform.position, npc.PlayerPosition) <= npc.FollowDistance)
            {
                npc.ClearMovement(); // close enough, it does not push him
                return;
            }
            if (Time.time < nextPath && !npc.Mover.ConsumeStuck())
                return;
            nextPath = Time.time + npc.Data.repathInterval;
            npc.WaddleTo(npc.PlayerPosition);
        }

        public void Exit() { }
    }
}
