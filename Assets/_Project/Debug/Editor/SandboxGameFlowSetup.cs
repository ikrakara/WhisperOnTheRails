using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: creates the LevelData assets (L1, L2, Sandbox) if missing and a Managers object
    // with GameStateManager and LevelTimer in the sandbox (goal 1 delivery, 40 s, no next scene = Victory).
    public static class SandboxGameFlowSetup
    {
        private const string LevelsFolder = "Assets/_Project/Data/Levels";

        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Game Flow Test")]
        private static void Setup()
        {
            ChannelLogProbe probe = UnityEngine.Object.FindFirstObjectByType<ChannelLogProbe>();
            if (probe == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup", "Open Sandbox_Ikranur and run the earlier sandbox setups first.", "OK");
                return;
            }

            EnsureLevelData("LevelData_L1", "Blossom Village", 3, 180f, "L2");
            EnsureLevelData("LevelData_L2", "Mushroom Forest", 4, 210f, "");
            LevelData sandboxLevel = EnsureLevelData("LevelData_Sandbox", "Sandbox", 1, 40f, "");

            GameObject managers = GameObject.Find("Managers");
            if (managers == null)
            {
                managers = new GameObject("Managers");
                Undo.RegisterCreatedObjectUndo(managers, "Create Managers");
            }

            GameStateManager gameState = managers.GetComponent<GameStateManager>();
            if (gameState == null)
            {
                gameState = Undo.AddComponent<GameStateManager>(managers);
            }
            SerializedObject stateSo = new SerializedObject(gameState);
            stateSo.FindProperty("level").objectReferenceValue = sandboxLevel;
            stateSo.FindProperty("onStateChanged").objectReferenceValue = FindAsset<GameStateEventChannel>("OnStateChanged");
            stateSo.FindProperty("onDeliveryCompleted").objectReferenceValue = FindAsset<IntEventChannel>("OnDeliveryCompleted");
            stateSo.FindProperty("onDurabilityChanged").objectReferenceValue = FindAsset<IntEventChannel>("OnDurabilityChanged");
            stateSo.FindProperty("onTimerTick").objectReferenceValue = FindAsset<IntEventChannel>("OnTimerTick");
            stateSo.ApplyModifiedProperties();

            LevelTimer timer = managers.GetComponent<LevelTimer>();
            if (timer == null)
            {
                timer = Undo.AddComponent<LevelTimer>(managers);
            }
            SerializedObject timerSo = new SerializedObject(timer);
            timerSo.FindProperty("level").objectReferenceValue = sandboxLevel;
            timerSo.FindProperty("onTimerTick").objectReferenceValue = FindAsset<IntEventChannel>("OnTimerTick");
            timerSo.FindProperty("onPickup").objectReferenceValue = FindAsset<VoidEventChannel>("OnPickup");
            timerSo.ApplyModifiedProperties();

            SerializedObject probeSo = new SerializedObject(probe);
            SerializedProperty ints = probeSo.FindProperty("intChannels");
            UnityEngine.Object[] intChannels =
            {
                FindAsset<IntEventChannel>("OnDamaged"),
                FindAsset<IntEventChannel>("OnDurabilityChanged"),
                FindAsset<IntEventChannel>("OnDeliveryCompleted"),
                FindAsset<IntEventChannel>("OnTimerTick")
            };
            ints.arraySize = intChannels.Length;
            for (int i = 0; i < intChannels.Length; i++)
            {
                ints.GetArrayElementAtIndex(i).objectReferenceValue = intChannels[i];
            }
            probeSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(managers.scene);
            Selection.activeGameObject = managers;
            Debug.Log("[SandboxGameFlowSetup] Done: LevelData_L1/L2/Sandbox, Managers (GameStateManager + LevelTimer). Save the scene (Ctrl+S).");
        }

        private static LevelData EnsureLevelData(string assetName, string displayName, int goal, float time, string nextScene)
        {
            string path = $"{LevelsFolder}/{assetName}.asset";
            LevelData existing = AssetDatabase.LoadAssetAtPath<LevelData>(path);
            if (existing != null)
            {
                return existing;
            }

            LevelData data = ScriptableObject.CreateInstance<LevelData>();
            data.displayName = displayName;
            data.deliveryGoal = goal;
            data.timeLimit = time;
            data.nextSceneName = nextScene;
            AssetDatabase.CreateAsset(data, path);
            AssetDatabase.SaveAssets();
            return data;
        }

        private static T FindAsset<T>(string assetName) where T : UnityEngine.Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName)
                {
                    return asset;
                }
            }
            Debug.LogWarning($"[SandboxGameFlowSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
