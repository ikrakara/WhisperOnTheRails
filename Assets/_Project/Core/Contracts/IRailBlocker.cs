namespace WhisperOnTheRails.Core
{
    // Something on the rail that can stop the train (switch barrier). Used only by Ikranur's train and rail code.
    public interface IRailBlocker
    {
        bool IsBlocking { get; }
        float StopDistance { get; }
    }
}
