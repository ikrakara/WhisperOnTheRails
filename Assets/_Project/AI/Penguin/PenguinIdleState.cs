using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Stands around, takes a few steps now and then and waits for somebody to like.
    public sealed class PenguinIdleState : IState
    {
        private readonly PenguinNPC npc;
        private float nextStroll;

        public PenguinIdleState(PenguinNPC owner) => npc = owner;

        public void Enter()
        {
            npc.ClearMovement();
            npc.StayHere();
            nextStroll = Time.time + Random.Range(2f, 4f);
        }

        public void Tick()
        {
            if (npc.HasSnowball)
            {
                npc.ToPlay();
                return;
            }
            if (npc.NoticesPlayer)
            {
                npc.ToFollow();
                return;
            }
            if (Time.time < nextStroll)
                return;
            nextStroll = Time.time + Random.Range(4f, 7f);
            npc.Stroll();
        }

        public void Exit() { }
    }
}
