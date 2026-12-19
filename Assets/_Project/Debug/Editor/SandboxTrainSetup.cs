using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Rail;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: builds a test rail loop and adds the movement components to GreyTrain
    // in the open sandbox scene, so nothing has to be wired by hand.
    public static class SandboxTrainSetup
    {
        private static readonly Vector2[] TestWaypoints =
        {
            new Vector2(-6f, 0f), new Vector2(6f, 0f), new Vector2(6f, -3f), new Vector2(-6f, -3f)
        };

        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Train Movement Test")]
        private static void Setup()
        {
            GameObject train = GameObject.Find("GreyTrain");
            if (train == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup", "Open Sandbox_Ikranur first; no 'GreyTrain' found.", "OK");
                return;
            }

            RailPath path = UnityEngine.Object.FindFirstObjectByType<RailPath>();
            if (path == null)
            {
                path = CreateTestPath();
            }

            if (train.GetComponent<TrainInput>() == null)
            {
                Undo.AddComponent<TrainInput>(train);
            }
            TrainMovement movement = train.GetComponent<TrainMovement>();
            if (movement == null)
            {
                movement = Undo.AddComponent<TrainMovement>(train);
            }

            SerializedObject serialized = new SerializedObject(movement);
            serialized.FindProperty("data").objectReferenceValue = FindAsset<TrainData>("TrainData");
            serialized.FindProperty("railPath").objectReferenceValue = path;
            serialized.FindProperty("onEmergencyBrake").objectReferenceValue = FindAsset<VoidEventChannel>("OnEmergencyBrake");
            serialized.ApplyModifiedProperties();

            Undo.RecordObject(train.transform, "Move GreyTrain to path start");
            train.transform.position = TestWaypoints[0];

            EditorSceneManager.MarkSceneDirty(train.scene);
            Selection.activeGameObject = train;
            Debug.Log("[SandboxTrainSetup] GreyTrain is ready: TrainInput + TrainMovement on TestRailPath. Save the scene (Ctrl+S).");
        }

        private static RailPath CreateTestPath()
        {
            GameObject root = new GameObject("TestRailPath");
            Undo.RegisterCreatedObjectUndo(root, "Create TestRailPath");
            for (int i = 0; i < TestWaypoints.Length; i++)
            {
                GameObject waypoint = new GameObject($"WP_{i}");
                waypoint.transform.SetParent(root.transform);
                waypoint.transform.position = TestWaypoints[i];
            }
            return root.AddComponent<RailPath>();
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
            Debug.LogWarning($"[SandboxTrainSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
