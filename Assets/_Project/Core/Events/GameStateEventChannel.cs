using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Event channel with a GameState payload (state changes from the GameStateManager).
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Events/Game State Event Channel", fileName = "GameStateEventChannel")]
    public class GameStateEventChannel : EventChannel<GameState>
    {
    }
}
