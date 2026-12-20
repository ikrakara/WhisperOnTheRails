using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: adds the F1 AI debug overlay and its train line to Sandbox_Ikranur, L1 and L2.
    // Safe to run more than once. Ends with Sandbox_Ikranur open for testing with NpcDebugDummy.
    public static class AIDebugOverlaySetup
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        private static readonly string[] SceneNames = { "Sandbox_Ikranur", "L1", "L2" };

        [MenuItem("Tools/WhisperOnTheRails/Build/Add F1 AI Overlay (Sandbox, L1, L2)")]
        private static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            foreach (string sceneName in SceneNames)
            {
                Apply(sceneName);
            }
            EditorSceneManager.OpenScene($"{ScenesFolder}/Sandbox_Ikranur.unity");
            Debug.Log("[AIDebugOverlaySetup] Done: AIDebugOverlay in Sandbox_Ikranur, L1 and L2. Press F1 in Play mode.");
        }

        private static void Apply(string sceneName)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesFolder}/{sceneName}.unity");
            if (UnityEngine.Object.FindFirstObjectByType<AIDebugOverlay>() != null)
            {
                return;
            }

            GameObject hud = GameObject.Find("HUD");
            if (hud == null)
            {
                Debug.LogWarning($"[AIDebugOverlaySetup] {sceneName}: no 'HUD' found; train line skipped.");
            }

            TMP_Text trainLine = hud != null ? CreateTrainLine(hud.transform) : null;

            GameObject overlayGo = new GameObject("AIDebugOverlay");
            AIDebugOverlay overlay = overlayGo.AddComponent<AIDebugOverlay>();
            SerializedObject so = new SerializedObject(overlay);
            so.FindProperty("registry").objectReferenceValue = Asset<NpcDebugRegistry>("NpcDebugRegistry");
            so.FindProperty("anchor").objectReferenceValue = Asset<TrainAnchor>("TrainAnchor");
            so.FindProperty("lineMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath);
            so.FindProperty("trainLine").objectReferenceValue = trainLine;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static TMP_Text CreateTrainLine(Transform hud)
        {
            GameObject go = new GameObject("OverlayTrainLine", typeof(RectTransform));
            go.layer = hud.gameObject.layer;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(hud, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(40f, -90f);
            rect.sizeDelta = new Vector2(1400f, 50f);

            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = "SPEED 0.0   NOISE 0.0";
            text.fontSize = 30f;
            text.alignment = TextAlignmentOptions.Left;
            text.color = new Color(0.18f, 0.16f, 0.15f);
            return text;
        }

        private static T Asset<T>(string assetName) where T : UnityEngine.Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName)
                {
                    return asset;
                }
            }
            Debug.LogWarning($"[AIDebugOverlaySetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
