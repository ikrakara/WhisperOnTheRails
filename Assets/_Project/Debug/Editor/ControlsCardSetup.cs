using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: "controls are explained in game" (Player Control rubric).
    // - Imports the 16x16 icons in UI/Icons (PPU 16, Point, no compression).
    // - Builds ControlsCard.prefab: one row per action = icon + keyboard key + gamepad button + short word.
    // - L1: a ControlHints strip (bottom of the screen: icon + key per action); it fades out after the first delivery.
    // - L1, L2: the Pause box shows the ControlsCard instead of the old text list (keyboard and gamepad layouts);
    //   the canvas scales with screen height so the Pause box fits on any aspect ratio.
    // Safe to run again: the prefab is rebuilt in place (GUID kept), existing instances are reused.
    public static class ControlsCardSetup
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string IconsFolder = "Assets/_Project/UI/Icons";
        private const string CardPrefabPath = "Assets/_Project/UI/Prefabs/ControlsCard.prefab";
        private const string CardName = "ControlsCard";
        private const string HintsName = "ControlHints";

        private const float CardWidth = 640f;
        private const float RowHeight = 48f;
        private const float Padding = 16f;

        private static readonly Color Ink = new Color(0.18f, 0.16f, 0.15f);        // #2F2A26
        private static readonly Color Parchment = new Color(0.97f, 0.95f, 0.92f);  // #F7F3EB
        private static readonly Color Village = new Color(0.56f, 0.70f, 0.60f);    // #8FB399
        private static readonly Color Mushroom = new Color(0.90f, 0.80f, 0.69f);   // #E6CBB0

        // icon, keyboard, gamepad, word. TODO before submission: check the gamepad column against the Input Actions.
        private static readonly string[,] Rows =
        {
            { "icon_speed", "W / S", "RT / LT", "Speed" },
            { "icon_junction", "A / D", "L Stick", "Junction" },
            { "icon_jump", "Space", "A", "Jump" },
            { "icon_horn", "H", "B", "Horn" },
            { "icon_deliver", "E", "X", "Deliver" },
            { "icon_brake", "L Shift", "RB", "Brake" },
            { "icon_pause", "Esc", "Start", "Pause" }
        };

        private static Sprite rounded;

        [MenuItem("Tools/WhisperOnTheRails/Build/Setup Control Prompts (ControlsCard, L1 hints, Pause)")]
        private static void SetupAll()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            if (!EditorUtility.DisplayDialog("Setup control prompts",
                "This builds ControlsCard.prefab, adds the control prompts to L1 and puts the card into the Pause panel of L1 and L2. Continue?",
                "Setup", "Cancel"))
            {
                return;
            }

            rounded = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            string startScene = SceneManager.GetActiveScene().path;

            ImportIcons();
            GameObject cardPrefab = BuildCardPrefab();
            SetupLevel("L1", cardPrefab, true);
            SetupLevel("L2", cardPrefab, false);

            if (!string.IsNullOrEmpty(startScene))
            {
                EditorSceneManager.OpenScene(startScene);
            }
            Debug.Log("[ControlsCardSetup] Done: icons, ControlsCard.prefab, L1 hints, Pause card in L1 and L2.");
        }

        // ---------- Icons ----------

        private static void ImportIcons()
        {
            for (int i = 0; i < Rows.GetLength(0); i++)
            {
                string path = $"{IconsFolder}/{Rows[i, 0]}.png";
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[ControlsCardSetup] Icon not found: {path}");
                    continue;
                }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        // ---------- Card prefab ----------

        private static GameObject BuildCardPrefab()
        {
            int rowCount = Rows.GetLength(0);
            float height = rowCount * RowHeight + 2f * Padding;

            GameObject root = new GameObject(CardName, typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(CardWidth, height);
            Image background = root.AddComponent<Image>();
            background.sprite = rounded;
            background.type = Image.Type.Sliced;
            background.color = new Color(Parchment.r, Parchment.g, Parchment.b, 0.92f);
            background.raycastTarget = false;

            for (int i = 0; i < rowCount; i++)
            {
                float y = height * 0.5f - Padding - RowHeight * (i + 0.5f);
                GameObject row = Rect($"Row_{Rows[i, 3]}", root.transform, new Vector2(0f, y), new Vector2(CardWidth - 2f * Padding, RowHeight));

                GameObject icon = Rect("Icon", row.transform, new Vector2(-260f, 0f), new Vector2(44f, 44f));
                Image iconImage = icon.AddComponent<Image>();
                iconImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/{Rows[i, 0]}.png");
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;

                Key(row.transform, "Key", Rows[i, 1], new Vector2(-140f, 0f), 150f, Parchment);
                Key(row.transform, "Pad", Rows[i, 2], new Vector2(20f, 0f), 130f, Village);

                TMP_Text word = Text("Word", row.transform, new Vector2(195f, 0f), new Vector2(180f, RowHeight), 32f, Rows[i, 3]);
                word.alignment = TextAlignmentOptions.Left;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CardPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // A key cap: rounded box with an outline-coloured border and the key name inside.
        private static void Key(Transform parent, string objectName, string label, Vector2 position, float width, Color fill)
        {
            GameObject border = Rect(objectName, parent, position, new Vector2(width, 44f));
            Image borderImage = border.AddComponent<Image>();
            borderImage.sprite = rounded;
            borderImage.type = Image.Type.Sliced;
            borderImage.color = Ink;
            borderImage.raycastTarget = false;

            GameObject face = Rect("Face", border.transform, Vector2.zero, new Vector2(width - 6f, 38f));
            Image faceImage = face.AddComponent<Image>();
            faceImage.sprite = rounded;
            faceImage.type = Image.Type.Sliced;
            faceImage.color = fill;
            faceImage.raycastTarget = false;

            Text("Label", face.transform, Vector2.zero, new Vector2(width - 10f, 38f), 26f, label);
        }

        // ---------- Scenes ----------

        private static void SetupLevel(string sceneName, GameObject cardPrefab, bool addHints)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesFolder}/{sceneName}.unity");
            GameObject canvas = null;
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.name == "UI Canvas")
                {
                    canvas = go;
                }
            }
            if (canvas == null)
            {
                Debug.LogError($"[ControlsCardSetup] {sceneName}: 'UI Canvas' not found, scene skipped.");
                return;
            }

            // Scale the UI by screen height, so the Pause box always fits vertically
            // (on screens wider than 16:9 or a short Game view it used to run off the top and bottom).
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.matchWidthOrHeight = 1f;
            }

            if (addHints)
            {
                AddHints(canvas.transform);
            }

            Transform box = canvas.transform.Find("Panels/PausePanel/Box");
            if (box != null)
            {
                // Box: title, controls card, volume settings, three buttons. 1000 of the 1080 reference height.
                Size(box, Vector2.zero, new Vector2(760f, 1000f));
                Move(box, "Title", 445f);
                Transform body = box.Find("Body");
                if (body != null)
                {
                    body.gameObject.SetActive(false);   // replaced by the card (keyboard and gamepad)
                }
                GameObject card = Instance(box, cardPrefab, CardName);
                Size(card.transform, new Vector2(0f, 215f), card.GetComponent<RectTransform>().sizeDelta);
                Move(box, "SettingsPanel", -60f);
                Move(box, "ResumeButton", -200f);
                Move(box, "RestartButton", -300f);
                Move(box, "MainMenuButton", -400f);
            }
            else
            {
                Debug.LogWarning($"[ControlsCardSetup] {sceneName}: Panels/PausePanel/Box not found.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        // In-game prompts: one strip at the bottom of the screen (below the rail loop, so no rail or station is covered).
        // Each item = action icon + key cap (keyboard); the gamepad layout is in the Pause card.
        // The strip is a scene object (it carries ControlHints), so no prefab instance gets an override.
        private const float ItemWidth = 190f;
        private const float StripHeight = 64f;

        private static void AddHints(Transform canvas)
        {
            int count = Rows.GetLength(0);
            float stripWidth = count * ItemWidth + 20f;

            Transform existing = canvas.Find(HintsName);
            GameObject hints = existing != null ? existing.gameObject : new GameObject(HintsName, typeof(RectTransform));
            for (int i = hints.transform.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(hints.transform.GetChild(i).gameObject);   // rebuilt every run
            }
            hints.layer = canvas.gameObject.layer;
            RectTransform rect = hints.GetComponent<RectTransform>();
            rect.SetParent(canvas, false);
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 12f);
            rect.sizeDelta = new Vector2(stripWidth, StripHeight);
            rect.localScale = Vector3.one;

            // Below the panels, so Pause and the end panels cover the prompts.
            Transform panels = canvas.Find("Panels");
            if (panels != null)
            {
                rect.SetSiblingIndex(panels.GetSiblingIndex());
            }

            Image background = hints.GetComponent<Image>();
            if (background == null)
            {
                background = hints.AddComponent<Image>();
            }
            background.sprite = rounded;
            background.type = Image.Type.Sliced;
            background.color = new Color(Parchment.r, Parchment.g, Parchment.b, 0.9f);
            background.raycastTarget = false;

            for (int i = 0; i < count; i++)
            {
                float x = -stripWidth * 0.5f + 10f + ItemWidth * (i + 0.5f);
                GameObject item = Rect($"Hint_{Rows[i, 3]}", hints.transform, new Vector2(x, 0f), new Vector2(ItemWidth, StripHeight));

                GameObject icon = Rect("Icon", item.transform, new Vector2(-66f, 0f), new Vector2(40f, 40f));
                Image iconImage = icon.AddComponent<Image>();
                iconImage.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconsFolder}/{Rows[i, 0]}.png");
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;

                Key(item.transform, "Key", Rows[i, 1], new Vector2(22f, 0f), 120f, Parchment);
            }

            if (hints.GetComponent<CanvasGroup>() == null)
            {
                hints.AddComponent<CanvasGroup>();
            }
            ControlHints controlHints = hints.GetComponent<ControlHints>();
            if (controlHints == null)
            {
                controlHints = hints.AddComponent<ControlHints>();
            }
            SerializedObject so = new SerializedObject(controlHints);
            so.FindProperty("onDeliveryCompleted").objectReferenceValue = Asset<IntEventChannel>("OnDeliveryCompleted");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- Helpers ----------

        private static GameObject Instance(Transform parent, GameObject prefab, string objectName)
        {
            Transform existing = parent.Find(objectName);
            if (existing != null)
            {
                return existing.gameObject;
            }
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = objectName;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            return go;
        }

        private static GameObject Rect(string objectName, Transform parent, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(objectName, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return go;
        }

        private static TMP_Text Text(string objectName, Transform parent, Vector2 position, Vector2 size, float fontSize, string content)
        {
            GameObject go = Rect(objectName, parent, position, size);
            TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Ink;
            text.raycastTarget = false;
            return text;
        }

        private static void Size(Transform transform, Vector2 position, Vector2 size)
        {
            RectTransform rect = transform as RectTransform;
            if (rect != null)
            {
                rect.anchoredPosition = position;
                rect.sizeDelta = size;
            }
        }

        private static void Move(Transform parent, string childName, float y)
        {
            RectTransform rect = parent.Find(childName) as RectTransform;
            if (rect == null)
            {
                Debug.LogWarning($"[ControlsCardSetup] '{childName}' not found under '{parent.name}'.");
                return;
            }
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
        }

        private static T Asset<T>(string assetName) where T : Object
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name} {assetName}"))
            {
                T asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null && asset.name == assetName)
                {
                    return asset;
                }
            }
            Debug.LogWarning($"[ControlsCardSetup] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
