using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // "Who is there?" He stops and points the light at what he saw (or at the acorn that fell).
    // The light turns red while the player stays in it; leaving it in time saves him.
    public sealed class GuardSuspectState : IState
    {
        private const float LookTime = 1.6f;

        private readonly GuardNPC npc;
        private float sure;
        private float lastReason;
        private Vector2 spot;

        public GuardSuspectState(GuardNPC owner) => npc = owner;

        public void Enter()
        {
            npc.ClearMovement();
            sure = 0f;
            lastReason = Time.time;
            spot = npc.HasLure && !npc.SeesPlayer ? npc.LurePosition : (Vector2)npc.PlayerPosition;
            npc.ClearLure();
        }

        public void Tick()
        {
            if (npc.HasLure)
            {
                spot = npc.LurePosition;
                lastReason = Time.time;
                npc.ClearLure();
            }
            if (npc.SeesPlayer)
            {
                spot = npc.PlayerPosition;
                lastReason = Time.time;
                sure += Time.deltaTime / npc.NoticeTime;
            }
            else
            {
                sure = Mathf.Max(0f, sure - Time.deltaTime);
            }

            npc.LookAt(spot);
            npc.ShowAlarm(Mathf.Clamp01(sure));
            if (sure >= 1f)
                npc.ToChase();
            else if (Time.time - lastReason > LookTime)
                npc.ToPatrol();
        }

        public void Exit() { }
    }
}
