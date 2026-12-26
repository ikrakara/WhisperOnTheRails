using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WhisperOnTheRails.Core
{
    // What the player has finished so far, kept between two starts of the game (PlayerPrefs).
    // The level map unlocks L2 with it and shows the best result. The settings card can clear it.
    public static class LevelProgress
    {
        private const string HeartsKey = "LevelHearts_"; // 0 = not finished yet
        private const string SecondsKey = "LevelSeconds_";

        public static event Action Cleared;

        public static bool IsDone(string scene) => BestHearts(scene) > 0;
        public static int BestHearts(string scene) => PlayerPrefs.GetInt(HeartsKey + scene, 0);
        public static int BestSeconds(string scene) => PlayerPrefs.GetInt(SecondsKey + scene, 0);

        // More hearts are better; with the same hearts, more time left is better. True if this is the best result now.
        public static bool Save(string scene, int hearts, int secondsLeft)
        {
            hearts = Mathf.Max(1, hearts);
            int best = BestHearts(scene);
            if (hearts < best || (hearts == best && secondsLeft <= BestSeconds(scene)))
                return false;
            PlayerPrefs.SetInt(HeartsKey + scene, hearts);
            PlayerPrefs.SetInt(SecondsKey + scene, secondsLeft);
            PlayerPrefs.Save();
            return true;
        }

        // Every level starts again as not finished; volume and the other settings stay.
        public static void Clear()
        {
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string scene = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
                PlayerPrefs.DeleteKey(HeartsKey + scene);
                PlayerPrefs.DeleteKey(SecondsKey + scene);
            }
            PlayerPrefs.Save();
            Cleared?.Invoke();
        }

        public static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }
}
