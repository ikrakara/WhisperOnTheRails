using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Per-level settings (Data/Levels/LevelData_L1, LevelData_L2): delivery goal, time limit, pickup bonus, next scene.
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Data/Level Data", fileName = "LevelData_L1")]
    public class LevelData : ScriptableObject
    {
        public string displayName = "Blossom Village";
        [Min(1)] public int deliveryGoal = 3;
        [Min(1f), Tooltip("Seconds")] public float timeLimit = 180f;
        [Min(0f), Tooltip("Seconds added by an acorn")] public float pickupBonusSeconds = 10f;
        [Tooltip("Scene loaded after LevelComplete; empty means this is the last level (Victory)")]
        public string nextSceneName = "L2";
        public string mainMenuSceneName = "MainMenu";
        [Tooltip("Forest levels: after the last delivery the player must board the train to finish.")]
        public bool returnToTrain;
        [Tooltip("First level of the game; Play Again on the Victory panel starts here")]
        public string firstSceneName = "L1";
    }
}
