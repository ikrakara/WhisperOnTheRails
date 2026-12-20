using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: adds jump, horn, a station zone on TestSensor and a channel log probe to the sandbox.
    public static class SandboxJumpHornStationSetup
    {
        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Jump, Horn and Station Test")]
        private static void Setup()
        {
            GameObject train = GameObject.Find("GreyTrain");
            GameObject sensor = GameObject.Find("TestSensor");
            if (train == null || sensor == null || train.GetComponent<TrainMovement>() == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup",
                    "Open Sandbox_Ikranur and run 'Setup Train Movement Test' first (GreyTrain, TestSensor and TrainMovement are needed).", "OK");
                return;
            }

            Transform visual = EnsureVisualChild(train);

            TrainJump jump = GetOrAdd<TrainJump>(train);
            SerializedObject jumpSo = new SerializedObject(jump);
            jumpSo.FindProperty("data").objectReferenceValue = FindAsset<TrainData>("TrainData");
            jumpSo.FindProperty("visual").objectReferenceValue = visual;
            jumpSo.FindProperty("onJump").objectReferenceValue = FindAsset<VoidEventChannel>("OnJump");
            jumpSo.ApplyModifiedProperties();

            TrainHorn horn = GetOrAdd<TrainHorn>(train);
            SerializedObject hornSo = new SerializedObject(horn);
            hornSo.FindProperty("onHorn").objectReferenceValue = FindAsset<VoidEventChannel>("OnHorn");
            hornSo.ApplyModifiedProperties();

            StationZone zone = GetOrAdd<StationZone>(sensor);
            SerializedObject zoneSo = new SerializedObject(zone);
            zoneSo.FindProperty("station").objectReferenceValue = FindAsset<StationId>("Station_1");
            zoneSo.FindProperty("onTrainStoppedAtStation").objectReferenceValue = FindAsset<StationEventChannel>("OnTrainStoppedAtStation");
            zoneSo.ApplyModifiedProperties();

            SetupLogProbe();

            EditorSceneManager.MarkSceneDirty(train.scene);
            Selection.activeGameObject = train;
            Debug.Log("[SandboxJumpHornStationSetup] Done: TrainVisual, TrainJump, TrainHorn, StationZone on TestSensor, ChannelLogProbe. Save the scene (Ctrl+S).");
        }

        // Moves the sprite to a child so the jump can lift the picture while the body stays on the rail.
        private static Transform EnsureVisualChild(GameObject train)
        {
            Transform existing = train.transform.Find("TrainVisual");
            if (existing != null)
            {
                return existing;
            }

            GameObject child = new GameObject("TrainVisual");
            Undo.RegisterCreatedObjectUndo(child, "Create TrainVisual");
            child.transform.SetParent(train.transform, false);
            child.layer = train.layer;

            SpriteRenderer source = train.GetComponent<SpriteRenderer>();
            SpriteRenderer target = child.AddComponent<SpriteRenderer>();
            if (source != null)
            {
                target.sprite = source.sprite;
                target.color = source.color;
                target.sharedMaterial = source.sharedMaterial;
                target.sortingLayerName = source.sortingLayerName;
                target.sortingOrder = source.sortingOrder;
                Undo.DestroyObjectImmediate(source);
            }
            return child.transform;
        }

        private static void SetupLogProbe()
        {
            ChannelLogProbe probe = UnityEngine.Object.FindFirstObjectByType<ChannelLogProbe>();
            if (probe == null)
            {
                GameObject go = new GameObject("ChannelLogProbe");
                Undo.RegisterCreatedObjectUndo(go, "Create ChannelLogProbe");
                probe = go.AddComponent<ChannelLogProbe>();
            }

            SerializedObject so = new SerializedObject(probe);
            FillArray(so.FindProperty("voidChannels"),
                FindAsset<VoidEventChannel>("OnHorn"), FindAsset<VoidEventChannel>("OnJump"), FindAsset<VoidEventChannel>("OnEmergencyBrake"));
            FillArray(so.FindProperty("stationChannels"), FindAsset<StationEventChannel>("OnTrainStoppedAtStation"));
            so.ApplyModifiedProperties();
        }

        private static void FillArray(SerializedProperty array, params UnityEngine.Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : Undo.AddComponent<T>(go);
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
            Debug.LogWarning($"[SandboxJumpHornStationSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
