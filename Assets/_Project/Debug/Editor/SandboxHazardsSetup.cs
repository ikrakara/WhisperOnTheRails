using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Interactables;
using WhisperOnTheRails.Rail;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: places a falling branch, a switch barrier and an acorn on the sandbox test loop
    // and adds TrainInteractor to GreyTrain.
    public static class SandboxHazardsSetup
    {
        // Test loop: (-6,0) -> (6,0) -> (6,-3) -> (-6,-3). Right side, bottom side, left side.
        private static readonly Vector2 BranchPosition = new Vector2(6f, -1.5f);
        private static readonly Vector2 BarrierPosition = new Vector2(0f, -3f);
        private static readonly Vector2 AcornPosition = new Vector2(-6f, -1.5f);

        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Hazards and Pickup Test")]
        private static void Setup()
        {
            GameObject train = GameObject.Find("GreyTrain");
            RailPath path = UnityEngine.Object.FindFirstObjectByType<RailPath>();
            GameObject sensor = GameObject.Find("TestSensor");
            ChannelLogProbe probe = UnityEngine.Object.FindFirstObjectByType<ChannelLogProbe>();
            if (train == null || path == null || sensor == null || probe == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup",
                    "Open Sandbox_Ikranur and run the earlier sandbox setups first.", "OK");
                return;
            }

            Sprite square = sensor.GetComponent<SpriteRenderer>().sprite;

            if (train.GetComponent<TrainInteractor>() == null)
            {
                Undo.AddComponent<TrainInteractor>(train);
            }

            if (GameObject.Find("TestBranch") == null)
            {
                GameObject branch = CreateBox("TestBranch", BranchPosition, new Vector2(1.2f, 0.3f),
                    new Color(0.64f, 0.34f, 0.23f), "Hazard", square);
                FallingBranch falling = branch.AddComponent<FallingBranch>();
                SerializedObject so = new SerializedObject(falling);
                so.FindProperty("anchor").objectReferenceValue = FindAsset<TrainAnchor>("TrainAnchor");
                so.ApplyModifiedProperties();
            }

            if (GameObject.Find("TestBarrier") == null)
            {
                GameObject barrier = new GameObject("TestBarrier");
                Undo.RegisterCreatedObjectUndo(barrier, "Create TestBarrier");
                barrier.transform.position = BarrierPosition;
                barrier.layer = LayerMask.NameToLayer("Hazard");

                // Stop zone in front of the gate; the train comes from the right on the bottom side.
                BoxCollider2D zone = barrier.AddComponent<BoxCollider2D>();
                zone.isTrigger = true;
                zone.offset = new Vector2(0.75f, 0f);
                zone.size = new Vector2(1.5f, 1f);

                GameObject gate = new GameObject("Gate");
                gate.transform.SetParent(barrier.transform, false);
                gate.transform.localScale = new Vector3(0.3f, 1.2f, 1f);
                SpriteRenderer gateRenderer = gate.AddComponent<SpriteRenderer>();
                gateRenderer.sprite = square;
                gateRenderer.sortingLayerName = "Characters";

                SwitchBarrier switchBarrier = barrier.AddComponent<SwitchBarrier>();
                SerializedObject so = new SerializedObject(switchBarrier);
                so.FindProperty("railPath").objectReferenceValue = path;
                so.FindProperty("gateRenderer").objectReferenceValue = gateRenderer;
                so.ApplyModifiedProperties();
            }

            if (GameObject.Find("TestAcorn") == null)
            {
                GameObject acorn = CreateBox("TestAcorn", AcornPosition, new Vector2(0.5f, 0.5f),
                    new Color(0.90f, 0.80f, 0.69f), "Interactable", square);
                AcornPickup pickup = acorn.AddComponent<AcornPickup>();
                SerializedObject so = new SerializedObject(pickup);
                so.FindProperty("onPickup").objectReferenceValue = FindAsset<VoidEventChannel>("OnPickup");
                so.ApplyModifiedProperties();
            }

            SerializedObject probeSo = new SerializedObject(probe);
            SerializedProperty voids = probeSo.FindProperty("voidChannels");
            UnityEngine.Object[] voidChannels =
            {
                FindAsset<VoidEventChannel>("OnHorn"),
                FindAsset<VoidEventChannel>("OnJump"),
                FindAsset<VoidEventChannel>("OnEmergencyBrake"),
                FindAsset<VoidEventChannel>("OnPickup")
            };
            voids.arraySize = voidChannels.Length;
            for (int i = 0; i < voidChannels.Length; i++)
            {
                voids.GetArrayElementAtIndex(i).objectReferenceValue = voidChannels[i];
            }
            probeSo.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(train.scene);
            Selection.activeGameObject = train;
            Debug.Log("[SandboxHazardsSetup] Done: TestBranch (right), TestBarrier (bottom), TestAcorn (left), TrainInteractor. Save the scene (Ctrl+S).");
        }

        private static GameObject CreateBox(string objectName, Vector2 position, Vector2 scale, Color color, string layerName, Sprite sprite)
        {
            GameObject go = new GameObject(objectName);
            Undo.RegisterCreatedObjectUndo(go, "Create " + objectName);
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            go.layer = LayerMask.NameToLayer(layerName);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingLayerName = "Characters";

            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = Vector2.one;
            return go;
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
            Debug.LogWarning($"[SandboxHazardsSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
