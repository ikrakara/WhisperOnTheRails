using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WhisperOnTheRails.PlayerEditor
{
    // One click for L1: puts Sema's enemy owl in Whisper Grove at (0, 14) with her own tool,
    // runs her walk animation setup, then re-applies the Mother Owl look. Safe to run again.
    public static class OwlPlacement
    {
        [MenuItem("Tools/WhisperOnTheRails/Proto/Place Grove Owl And NPC Animations")]
        public static void Run()
        {
            bool hasOwl = false;
            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (mb.GetType().Name == "OwlNPC")
                    hasOwl = true;

            if (!hasOwl)
            {
                var spot = new GameObject("OwlSpot");
                spot.transform.position = new Vector3(0f, 14f, 0f);
                Selection.activeGameObject = spot;
                EditorApplication.ExecuteMenuItem("Tools/WhisperOnTheRails/NPC/Add Owl Here");
                Object.DestroyImmediate(spot);
            }
            EditorApplication.ExecuteMenuItem("Tools/WhisperOnTheRails/NPC/Setup Walk Animations In Open Scene");
            ZonesSetup.Run(); // keeps Mother Owl's look and the turtle data after the animation setup

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Owl] Grove owl " + (hasOwl ? "already there" : "added at (0, 14)") + "; NPC walk animations set. Scene saved.");
        }
    }
}
