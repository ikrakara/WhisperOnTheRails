using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Looks around for owlAwakeTime seconds; a new noise restarts the timer. Seeing the player raises the alarm.
    public sealed class OwlAwakeState : IState
    {
        private readonly OwlNPC owl;
        private float sleepAt;

        public OwlAwakeState(OwlNPC owner)
        {
            owl = owner;
        }

        public void Enter()
        {
            owl.ShowFrames(owl.AwakeFrames);
            sleepAt = Time.time + owl.Data.owlAwakeTime;
        }

        public void Tick()
        {
            if (owl.SeesPlayer)
            {
                owl.ToAlarm();
                return;
            }

            if (owl.ConsumeWoken())
                sleepAt = Time.time + owl.Data.owlAwakeTime;

            if (Time.time >= sleepAt)
                owl.ToSleep();
        }

        public void Exit() { }
    }
}
