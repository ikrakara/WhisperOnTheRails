using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: builds a UI Canvas with the HUD (durability bar, time, deliveries) and an EventSystem
    // in the open sandbox scene, and wires HudController to the shared channels.
    public static class SandboxHudSetup
    {
        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup HUD Test")]
        private static void Setup()
        {
            GameObject managers = GameObject.Find("Managers");
            if (managers == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup", "Run 'Setup Game Flow Test' first (Managers is needed).", "OK");
                return;
            }
            if (GameObject.Find("UI Canvas") != null)
            {
                EditorUtility.DisplayDialog("Sandbox setup", "'UI Canvas' already exists in this scene.", "OK");
                return;
            }

            GameObject canvasGo = new GameObject("UI Canvas", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create UI Canvas");
            canvasGo.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject hud = CreateRect("HUD", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Vector2.zero);

            // Durability bar, top left.
            GameObject bar = CreateRect("DurabilityBar", hud.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -40f), new Vector2(360f, 36f));
            bar.AddComponent<Image>().color = new Color(0.18f, 0.16f, 0.15f, 0.85f);
            GameObject fill = CreateRect("Fill", bar.transform, Vector2.zero, Vector2.one, new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            Image fillImage = fill.AddComponent<Image>();

            // Time, top centre.
            TMP_Text timeText = CreateText("TimeText", hud.transform, new Vector2(0.5f, 1f), new Vector2(0f, -30f), TextAlignmentOptions.Center, "0:00");
            // Deliveries, top right.
            TMP_Text deliveryText = CreateText("DeliveryText", hud.transform, new Vector2(1f, 1f), new Vector2(-40f, -30f), TextAlignmentOptions.Right, "0/0");

            HudController controller = hud.AddComponent<HudController>();
            SerializedObject so = new SerializedObject(controller);
            LevelTimer timer = managers.GetComponent<LevelTimer>();
            SerializedObject timerSo = timer != null ? new SerializedObject(timer) : null;
            so.FindProperty("level").objectReferenceValue = timerSo != null ? timerSo.FindProperty("level").objectReferenceValue : null;
            so.FindProperty("trainData").objectReferenceValue = FindAsset<TrainData>("TrainData");
            so.FindProperty("onDurabilityChanged").objectReferenceValue = FindAsset<IntEventChannel>("OnDurabilityChanged");
            so.FindProperty("onDamaged").objectReferenceValue = FindAsset<IntEventChannel>("OnDamaged");
            so.FindProperty("onTimerTick").objectReferenceValue = FindAsset<IntEventChannel>("OnTimerTick");
            so.FindProperty("onDeliveryCompleted").objectReferenceValue = FindAsset<IntEventChannel>("OnDeliveryCompleted");
            so.FindProperty("durabilityFill").objectReferenceValue = fill.GetComponent<RectTransform>();
            so.FindProperty("durabilityFillImage").objectReferenceValue = fillImage;
            so.FindProperty("timeText").objectReferenceValue = timeText;
            so.FindProperty("deliveryText").objectReferenceValue = deliveryText;
            so.ApplyModifiedProperties();

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
            {
                GameObject eventSystem = new GameObject("EventSystem");
                Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
                eventSystem.AddComponent<EventSystem>();
                eventSystem.AddComponent<InputSystemUIInputModule>();
            }

            EditorSceneManager.MarkSceneDirty(canvasGo.scene);
            Selection.activeGameObject = hud;
            Debug.Log("[SandboxHudSetup] Done: UI Canvas with HUD (durability bar, time, deliveries) and EventSystem. Save the scene (Ctrl+S).");
        }

        private static GameObject CreateRect(string objectName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
            return go;
        }

        private static TMP_Text CreateText(string objectName, Transform parent, Vector2 anchor, Vector2 position,
            TextAlignmentOptions alignment, string startText)
        {
            GameObject go = CreateRect(objectName, parent, anchor, anchor, anchor, position, new Vector2(320f, 60f));
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = startText;
            text.fontSize = 44f;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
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
            Debug.LogWarning($"[SandboxHudSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
