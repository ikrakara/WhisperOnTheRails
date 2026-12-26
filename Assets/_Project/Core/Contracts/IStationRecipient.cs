namespace WhisperOnTheRails.Core
{
    // The NPC that receives the letter at a station. StationId only knows this interface, never the NPC class.
    public interface IStationRecipient
    {
        bool IsAtStation { get; }
        bool IsScared { get; } // a fox is near: it takes no letter now
    }
}
