using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only helper: adds the Pause, LevelComplete, Victory and GameOver panels (with buttons and the
    // control list) under the sandbox UI Canvas and wires GamePanels to the GameStateManager.
    public static class SandboxPanelsSetup
    {
        private const string ControlsText =
            "Throttle  W / S\nJump  Space\nHorn  H\nDeliver  E\nEmergency brake  Left Shift\nPause  Esc";

        [MenuItem("Tools/WhisperOnTheRails/Sandbox/Setup Panels Test")]
        private static void Setup()
        {
            GameObject canvas = GameObject.Find("UI Canvas");
            GameObject managers = GameObject.Find("Managers");
            GameStateManager gameState = managers != null ? managers.GetComponent<GameStateManager>() : null;
            if (canvas == null || gameState == null)
            {
                EditorUtility.DisplayDialog("Sandbox setup", "Run 'Setup Game Flow Test' and 'Setup HUD Test' first.", "OK");
                return;
            }
            if (canvas.transform.Find("Panels") != null)
            {
                EditorUtility.DisplayDialog("Sandbox setup", "'Panels' already exists under UI Canvas.", "OK");
                return;
            }

            GameObject root = CreateRect("Panels", canvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Undo.RegisterCreatedObjectUndo(root, "Create Panels");

            GameObject pause = CreatePanel(root.transform, "PausePanel", "Paused", ControlsText,
                out Button pauseResume, "Resume", out Button pauseRestart, "Restart", out Button pauseMenu, "Main Menu");
            GameObject levelComplete = CreatePanel(root.transform, "LevelCompletePanel", "Level Complete", "All letters delivered!",
                out Button lcContinue, "Continue", out Button lcRestart, "Restart", out Button lcMenu, "Main Menu");
            GameObject victory = CreatePanel(root.transform, "VictoryPanel", "Victory", "Every whisper reached its friend.",
                out Button vRestart, "Play Again", out Button vMenu, "Main Menu", out Button _, null);
            GameObject gameOver = CreatePanel(root.transform, "GameOverPanel", "Game Over", "The mail did not arrive in time.",
                out Button goRestart, "Restart", out Button goMenu, "Main Menu", out Button __, null);

            GamePanels panels = root.AddComponent<GamePanels>();
            SerializedObject so = new SerializedObject(panels);
            so.FindProperty("gameState").objectReferenceValue = gameState;
            so.FindProperty("onStateChanged").objectReferenceValue = FindAsset<GameStateEventChannel>("OnStateChanged");
            so.FindProperty("pausePanel").objectReferenceValue = pause;
            so.FindProperty("levelCompletePanel").objectReferenceValue = levelComplete;
            so.FindProperty("victoryPanel").objectReferenceValue = victory;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOver;
            so.FindProperty("pauseResume").objectReferenceValue = pauseResume;
            so.FindProperty("pauseRestart").objectReferenceValue = pauseRestart;
            so.FindProperty("pauseMainMenu").objectReferenceValue = pauseMenu;
            so.FindProperty("levelCompleteContinue").objectReferenceValue = lcContinue;
            so.FindProperty("levelCompleteRestart").objectReferenceValue = lcRestart;
            so.FindProperty("levelCompleteMainMenu").objectReferenceValue = lcMenu;
            so.FindProperty("victoryRestart").objectReferenceValue = vRestart;
            so.FindProperty("victoryMainMenu").objectReferenceValue = vMenu;
            so.FindProperty("gameOverRestart").objectReferenceValue = goRestart;
            so.FindProperty("gameOverMainMenu").objectReferenceValue = goMenu;
            so.ApplyModifiedProperties();

            EditorSceneManager.MarkSceneDirty(canvas.scene);
            Selection.activeGameObject = root;
            Debug.Log("[SandboxPanelsSetup] Done: Pause, LevelComplete, Victory and GameOver panels. Save the scene (Ctrl+S).");
        }

        // A dimmed full-screen panel with a centred box: title, body text and up to three buttons.
        private static GameObject CreatePanel(Transform parent, string objectName, string title, string body,
            out Button first, string firstLabel, out Button second, string secondLabel, out Button third, string thirdLabel)
        {
            GameObject panel = CreateRect(objectName, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            panel.AddComponent<Image>().color = new Color(0.18f, 0.16f, 0.15f, 0.7f);

            GameObject box = CreateRect("Box", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(760f, 760f));
            box.AddComponent<Image>().color = new Color(0.97f, 0.95f, 0.92f);

            CreateText("Title", box.transform, new Vector2(0f, 300f), new Vector2(700f, 90f), 64f, title);
            CreateText("Body", box.transform, new Vector2(0f, 110f), new Vector2(700f, 260f), 34f, body);

            first = firstLabel != null ? CreateButton(box.transform, firstLabel, new Vector2(0f, -110f)) : null;
            second = secondLabel != null ? CreateButton(box.transform, secondLabel, new Vector2(0f, -210f)) : null;
            third = thirdLabel != null ? CreateButton(box.transform, thirdLabel, new Vector2(0f, -310f)) : null;

            panel.SetActive(false);
            return panel;
        }

        private static Button CreateButton(Transform parent, string label, Vector2 position)
        {
            GameObject go = CreateRect(label.Replace(" ", "") + "Button", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), position, new Vector2(420f, 80f));
            Image image = go.AddComponent<Image>();
            image.color = new Color(0.56f, 0.70f, 0.60f);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.90f, 0.80f, 0.69f);
            colors.selectedColor = new Color(0.90f, 0.80f, 0.69f);
            button.colors = colors;

            TMP_Text text = CreateText("Label", go.transform, Vector2.zero, new Vector2(420f, 80f), 38f, label);
            text.color = new Color(0.18f, 0.16f, 0.15f);
            return button;
        }

        private static TMP_Text CreateText(string objectName, Transform parent, Vector2 position, Vector2 size, float fontSize, string content)
        {
            GameObject go = CreateRect(objectName, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.25f, 0.35f, 0.30f);
            return text;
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
            Debug.LogWarning($"[SandboxPanelsSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
