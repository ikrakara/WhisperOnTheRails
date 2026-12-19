using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: adds durability to GreyTrain, a DeliveryTracker for the test station,
    // and the damage and delivery channels to the log probe.
    public static class SandboxDeliveryDurabilitySetup
    {
        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Delivery and Durability Test")]
        private static void Setup()
        {
            GameObject train = GameObject.Find("GreyTrain");
            StationZone zone = UnityEngine.Object.FindFirstObjectByType<StationZone>();
            ChannelLogProbe probe = UnityEngine.Object.FindFirstObjectByType<ChannelLogProbe>();
            if (train == null || zone == null || probe == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup",
                    "Open Sandbox_Ikranur and run 'Setup Jump, Horn and Station Test' first.", "OK");
                return;
            }

            Transform visual = train.transform.Find("TrainVisual");
            TrainDurability durability = train.GetComponent<TrainDurability>();
            if (durability == null)
            {
                durability = Undo.AddComponent<TrainDurability>(train);
            }
            SerializedObject durabilitySo = new SerializedObject(durability);
            durabilitySo.FindProperty("data").objectReferenceValue = FindAsset<TrainData>("TrainData");
            durabilitySo.FindProperty("blinkRenderer").objectReferenceValue = visual != null ? visual.GetComponent<SpriteRenderer>() : null;
            durabilitySo.FindProperty("onDamaged").objectReferenceValue = FindAsset<IntEventChannel>("OnDamaged");
            durabilitySo.FindProperty("onDurabilityChanged").objectReferenceValue = FindAsset<IntEventChannel>("OnDurabilityChanged");
            durabilitySo.ApplyModifiedProperties();

            DeliveryTracker tracker = UnityEngine.Object.FindFirstObjectByType<DeliveryTracker>();
            if (tracker == null)
            {
                GameObject go = new GameObject("DeliveryTracker");
                Undo.RegisterCreatedObjectUndo(go, "Create DeliveryTracker");
                tracker = go.AddComponent<DeliveryTracker>();
            }
            SerializedObject trackerSo = new SerializedObject(tracker);
            trackerSo.FindProperty("onDeliveryCompleted").objectReferenceValue = FindAsset<IntEventChannel>("OnDeliveryCompleted");
            trackerSo.ApplyModifiedProperties();

            SerializedObject zoneSo = new SerializedObject(zone);
            zoneSo.FindProperty("tracker").objectReferenceValue = tracker;
            zoneSo.ApplyModifiedProperties();

            SerializedObject probeSo = new SerializedObject(probe);
            SerializedProperty ints = probeSo.FindProperty("intChannels");
            UnityEngine.Object[] intChannels =
            {
                FindAsset<IntEventChannel>("OnDamaged"),
                FindAsset<IntEventChannel>("OnDurabilityChanged"),
                FindAsset<IntEventChannel>("OnDeliveryCompleted")
            };
            ints.arraySize = intChannels.Length;
            for (int i = 0; i < intChannels.Length; i++)
            {
                ints.GetArrayElementAtIndex(i).objectReferenceValue = intChannels[i];
            }
            probeSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(train.scene);
            Selection.activeGameObject = train;
            Debug.Log("[SandboxDeliveryDurabilitySetup] Done: TrainDurability, DeliveryTracker, int channels on the log probe. Save the scene (Ctrl+S).");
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
            Debug.LogWarning($"[SandboxDeliveryDurabilitySetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
