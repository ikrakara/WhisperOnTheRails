namespace WhisperOnTheRails.Player
{
    // The order matters: the Animator's "State" parameter uses these numbers (4 was a dash, 7 is the hop).
    public enum PipState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Sneak = 3,
        Bump = 5,
        Whisper = 6
    }
}
