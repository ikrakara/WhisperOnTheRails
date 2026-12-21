using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Screeches (a loud noise at the player's position) and repeats it while the player stays in sight.
    // After owlAlarmTime without seeing the player it goes back to Awake.
    public sealed class OwlAlarmState : IState
    {
        private readonly OwlNPC owl;
        private float calmAt;

        public OwlAlarmState(OwlNPC owner)
        {
            owl = owner;
        }

        public void Enter()
        {
            owl.ShowFrames(owl.AlarmFrames);
            owl.RaiseAlarm();
            calmAt = Time.time + owl.Data.owlAlarmTime;
        }

        public void Tick()
        {
            if (Time.time < calmAt)
                return;

            if (owl.SeesPlayer)
            {
                owl.RaiseAlarm();
                calmAt = Time.time + owl.Data.owlAlarmTime;
                return;
            }

            owl.ToAwake();
        }

        public void Exit() { }
    }
}
