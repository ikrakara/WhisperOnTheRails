using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Runs after the player with a red light. Faster than walking, slower than running: Pip can get
    // away behind trees or into a bush, but running is loud and Hazel hears it.
    public sealed class GuardChaseState : IState
    {
        private readonly GuardNPC npc;
        private float lastSeen;
        private float nextPath;

        public GuardChaseState(GuardNPC owner) => npc = owner;

        public void Enter()
        {
            lastSeen = Time.time;
            nextPath = 0f;
            npc.ShowAlarm(1f);
            npc.SetRunning(true);
            npc.Whistle();
            npc.Mover.StopsShort = false; // nobody standing next to the player saves him
        }

        public void Tick()
        {
            if (npc.CanCatch)
            {
                npc.Catch();
                return;
            }

            if (npc.KeepsPlayerInView)
                lastSeen = Time.time;
            if (Time.time - lastSeen > npc.Data.loseSightTime)
            {
                npc.ToSearch();
                return;
            }

            if (Time.time >= nextPath || npc.Mover.ConsumeStuck())
            {
                nextPath = Time.time + npc.Data.repathInterval;
                // No way there (for example he stands on the ice): the guard stops and looks at him.
                if (!npc.RunToPlayer())
                    npc.LookAt(npc.PlayerPosition);
            }
        }

        public void Exit()
        {
            npc.SetRunning(false);
            npc.Mover.StopsShort = true;
            npc.ClearLure(); // an acorn that fell during the chase is old news now
        }
    }
}
