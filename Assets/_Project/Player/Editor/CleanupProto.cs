using UnityEditor;
using UnityEngine;

namespace WhisperOnTheRails.PlayerEditor
{
    // Deletes prototype files that are no longer used anywhere (replaced during the UI passes).
    public static class CleanupProto
    {
        private static readonly string[] Unused =
        {
            "Assets/_Project/Player/Scripts/SoundWaves.cs",
            "Assets/_Project/Proto/Sprites/wave.png",
            "Assets/_Project/Proto/Sprites/sign.png",
            "Assets/_Project/Proto/Sprites/turtle_1.png",
            "Assets/_Project/Proto/Sprites/turtle_2.png",
            "Assets/_Project/Proto/Sprites/shore.png",
        };

        [MenuItem("Tools/WhisperOnTheRails/Proto/Delete Unused Prototype Files")]
        public static void Run()
        {
            int n = 0;
            foreach (string path in Unused)
                if (AssetDatabase.DeleteAsset(path))
                    n++;
            Debug.Log("[Cleanup] Deleted " + n + " unused prototype file(s).");
        }
    }
}
