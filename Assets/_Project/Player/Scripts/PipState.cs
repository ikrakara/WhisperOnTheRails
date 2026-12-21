namespace WhisperOnTheRails.Player
{
    // The order matters: the Animator's "State" parameter uses these numbers.
    public enum PipState
    {
        Idle = 0,
        Walk = 1,
        Run = 2,
        Sneak = 3,
        Dash = 4,
        Bump = 5,
        Whisper = 6
    }
}
