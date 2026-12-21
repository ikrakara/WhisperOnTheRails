using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Adds NoiseLure to every enemy in the open scene, so thrown acorns distract them.
    public static class NoiseLureSetup
    {
        [MenuItem("Tools/WhisperOnTheRails/Proto/Add Acorn Hearing To Enemies")]
        public static void Run()
        {
            string[] found = AssetDatabase.FindAssets("t:NoiseEventChannel");
            if (found.Length == 0)
            {
                Debug.LogError("[NoiseLureSetup] OnNoise channel not found.");
                return;
            }
            var channel = AssetDatabase.LoadAssetAtPath<NoiseEventChannel>(AssetDatabase.GUIDToAssetPath(found[0]));
            int count = 0;
            foreach (EnemyNPC enemy in Object.FindObjectsByType<EnemyNPC>(FindObjectsSortMode.None))
            {
                NoiseLure lure = enemy.GetComponent<NoiseLure>();
                if (lure == null)
                    lure = enemy.gameObject.AddComponent<NoiseLure>();
                var so = new SerializedObject(lure);
                so.FindProperty("onNoise").objectReferenceValue = channel;
                so.ApplyModifiedPropertiesWithoutUndo();
                count++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[NoiseLureSetup] Acorn hearing added to " + count + " enemy(s). Save the scene.");
        }
    }
}
