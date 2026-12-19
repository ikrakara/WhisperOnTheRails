namespace WhisperOnTheRails.Core
{
    // Game states driven by the GameStateManager. Values are explicit because enums serialize as ints.
    public enum GameState
    {
        MainMenu = 0,
        Playing = 1,
        Paused = 2,
        LevelComplete = 3,
        Victory = 4,
        GameOver = 5
    }
}
