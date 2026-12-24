using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Runs to the snowball and flaps its wings around it. Then it forgets Pip for a while.
    public sealed class PenguinPlayState : IState
    {
        private readonly PenguinNPC npc;
        private float playUntil;

        public PenguinPlayState(PenguinNPC owner) => npc = owner;

        public bool Plays { get; private set; }

        public void Enter() => RunToSnowball();

        private void RunToSnowball()
        {
            Plays = false;
            npc.ForgetSnowball();
            if (!npc.WaddleTo(npc.SnowballPosition))
                StartPlaying();
        }

        private void StartPlaying()
        {
            Plays = true;
            npc.ClearMovement();
            playUntil = Time.time + npc.PlayTime;
        }

        public void Tick()
        {
            if (npc.HasSnowball) // one more!
            {
                RunToSnowball();
                return;
            }
            if (!Plays)
            {
                if (npc.ArrivedAtTarget || npc.Mover.ConsumeStuck())
                    StartPlaying();
                return;
            }
            if (Time.time < playUntil)
                return;
            npc.GetBored();
            npc.ToIdle();
        }

        public void Exit() => Plays = false;
    }
}
