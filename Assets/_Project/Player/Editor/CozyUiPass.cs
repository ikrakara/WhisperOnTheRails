using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.PlayerEditor
{
    // Cozy, wooden UI for the whole game: illustrated title screen with a logo, wooden frames on the
    // pause / level complete / victory / game over / settings panels, warm wooden buttons with
    // highlight colours for keyboard and gamepad, and a heart-pink health bar.
    public static class CozyUiPass
    {
        private const string Sprites = "Assets/_Project/Proto/Sprites/";
        private static readonly Color Ink = new Color(0.36f, 0.18f, 0.12f);
        private static readonly Color Cream = new Color(1f, 0.94f, 0.82f);

        [MenuItem("Tools/WhisperOnTheRails/Proto/Cozy UI Pass (Menu, Panels, All Scenes)")]
        public static void Run()
        {
            ImportSprites();
            EditorSceneManager.SaveOpenScenes();
            const string prefabPath = "Assets/_Project/UI/Prefabs/SettingsPanel.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            {
                GameObject pr = PrefabUtility.LoadPrefabContents(prefabPath);
                var prRect = (RectTransform)pr.transform;
                prRect.sizeDelta = new Vector2(600f, 220f);
                LayoutRows(prRect);
                PrefabUtility.SaveAsPrefabAsset(pr, prefabPath);
                PrefabUtility.UnloadPrefabContents(pr);
            }
            foreach (string name in new[] { "MainMenu", "L1", "L2" })
            {
                string path = "Assets/_Project/Scenes/" + name + ".unity";
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    continue;
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (name == "MainMenu")
                    TitleScreen();
                else
                {
                    PolishPassSetup.Run(); // same HUD in both levels
                    if (name == "L2")
                    {
                        L2Builder.Night();
                        L2Builder.Cards();
                    }
                    GamePanels();
                }
                StyleSettings(name == "MainMenu");
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/L1.unity", OpenSceneMode.Single);
            Debug.Log("[CozyUI] Title screen, panels, buttons and health bar restyled in MainMenu, L1 and L2.");
        }

        // ---------- title screen ----------

        private static void TitleScreen()
        {
            GameObject canvas = GameObject.Find("UI Canvas");
            if (canvas == null)
                return;
            Transform root = canvas.transform;

            Transform bg = root.Find("Background");
            if (bg != null)
            {
                var r = (RectTransform)bg;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
                var img = bg.GetComponent<Image>();
                img.sprite = Spr("ui_title_bg");
                img.color = Color.white;
                img.preserveAspect = false;
                bg.SetAsFirstSibling();
            }

            SetActive(root, "Title", false);
            SetActive(root, "Controls", false);

            Transform oldLogo = root.Find("Logo");
            if (oldLogo != null)
                Object.DestroyImmediate(oldLogo.gameObject);
            RectTransform logo = Rect("Logo", root, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(900f, 260f));
            var logoImg = logo.gameObject.AddComponent<Image>();
            logoImg.sprite = Spr("ui_logo");
            logoImg.preserveAspect = true;

            Transform tagline = root.Find("Tagline");
            if (tagline != null)
            {
                Place(tagline, new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(1200f, 50f));
                var t = tagline.GetComponent<TMP_Text>();
                t.text = "A hedgehog postman, a night train and a forest that listens.";
                t.fontSize = 32;
                t.fontStyle = FontStyles.Bold;
                t.color = Cream;
                t.alignment = TextAlignmentOptions.Center;
            }

            Transform play = root.Find("PlayButton");
            if (play != null)
            {
                Place(play, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(380f, 100f));
                StyleButton(play.GetComponent<Button>(), 44);
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "ControlsCard")
                    t.gameObject.SetActive(false);
                if (t.name == "SettingsPanel" && t.parent == root)
                    Place(t, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(600f, 230f));
            }

            Transform quit = root.Find("QuitButton");
            if (quit != null)
            {
                Place(quit, new Vector2(0.5f, 0.5f), new Vector2(0f, -125f), new Vector2(300f, 84f));
                StyleButton(quit.GetComponent<Button>(), 34);
            }
        }

        // ---------- in-game panels ----------

        private static void GamePanels()
        {
            GameObject canvas = GameObject.Find("UI Canvas");
            if (canvas == null)
                return;
            SetActiveDeep(canvas.transform, "ControlHints", false);
            // Panels must cover the in-game HUD (ProtoHud is another overlay canvas).
            var uiCanvas = canvas.GetComponent<Canvas>();
            uiCanvas.overrideSorting = true;
            uiCanvas.sortingOrder = 20;
            EditorUtility.SetDirty(uiCanvas);
            LayoutPause(canvas.transform);

            foreach (MonoBehaviour mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (mb.GetType().Name == "HudController")
                {
                    PipPrototypeSetup.Set(mb, "normalColor", new Color(1f, 0.38f, 0.48f));
                    PipPrototypeSetup.Set(mb, "lowColor", new Color(0.8f, 0.12f, 0.2f));
                }

            foreach (string name in new[] { "PausePanel", "GameOverPanel", "LevelCompletePanel", "VictoryPanel" })
            {
                Transform panel = FindDeep(canvas.transform, name);
                if (panel == null)
                    continue;
                var dim = panel.GetComponent<Image>();
                if (dim != null)
                {
                    dim.sprite = null;
                    dim.color = new Color(0.04f, 0.03f, 0.08f, 0.72f);
                }
                Transform box = panel.Find("Box");
                if (box == null)
                    continue;
                Frame(box.GetComponent<Image>());
                foreach (TMP_Text t in box.GetComponentsInChildren<TMP_Text>(true))
                {
                    if (t.GetComponentInParent<Button>() != null)
                        continue;
                    bool title = t.name == "Title";
                    t.color = title ? new Color(0.62f, 0.2f, 0.26f) : Ink;
                    t.fontStyle = FontStyles.Bold;
                    if (title)
                        t.fontSize = Mathf.Max(t.fontSize, 64f);
                }
                foreach (Button b in box.GetComponentsInChildren<Button>(true))
                    StyleButton(b, 34);
            }
        }

        // Pause: title, the two volume sliders, then Resume / Restart / Main Menu, all inside one frame.
        private static void LayoutPause(Transform canvas)
        {
            Transform panel = FindDeep(canvas, "PausePanel");
            Transform box = panel != null ? panel.Find("Box") : null;
            if (box == null)
                return;
            Place(box, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 820f));
            foreach (Transform t in box.GetComponentsInChildren<Transform>(true))
            {
                if (t.parent != box)
                    continue;
                switch (t.name)
                {
                    case "ControlsCard": t.gameObject.SetActive(false); break;
                    case "Body": t.gameObject.SetActive(false); break;
                    case "Title": Place(t, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(640f, 90f)); break;
                    case "SettingsPanel": Place(t, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(600f, 220f)); break;
                    case "ResumeButton": Place(t, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(420f, 90f)); break;
                    case "RestartButton": Place(t, new Vector2(0.5f, 0.5f), new Vector2(0f, -170f), new Vector2(420f, 90f)); break;
                    case "MainMenuButton": Place(t, new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(420f, 90f)); break;
                }
            }
        }

        private static void StyleSettings(bool framed)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != "SettingsPanel")
                    continue;
                var panelImage = t.GetComponent<Image>();
                if (panelImage == null && framed)
                    panelImage = t.gameObject.AddComponent<Image>();
                if (framed)
                    Frame(panelImage);
                else if (panelImage != null)
                    panelImage.color = Color.clear;
                foreach (TMP_Text label in t.GetComponentsInChildren<TMP_Text>(true))
                {
                    label.color = Ink;
                    label.fontStyle = FontStyles.Bold;
                }
                foreach (Slider s in t.GetComponentsInChildren<Slider>(true))
                {
                    Transform back = s.transform.Find("Background");
                    if (back != null)
                        Sliced(back.GetComponent<Image>(), "ui_track", 2f);
                    if (s.fillRect != null)
                        Sliced(s.fillRect.GetComponent<Image>(), "ui_fill", 2f);
                    if (s.handleRect != null)
                    {
                        var h = s.handleRect.GetComponent<Image>();
                        if (h != null)
                        {
                            h.sprite = Spr("acorn");
                            h.color = Color.white;
                            h.preserveAspect = true;
                        }
                    }
                }
                foreach (Button b in t.GetComponentsInChildren<Button>(true))
                    StyleButton(b, 30);
                LayoutRows((RectTransform)t);
            }
        }

        private static void Record(Object o)
        {
            if (o != null && PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }

        // One row per slider: label on the left, slider on the right, nothing overlaps.
        private static void LayoutRows(RectTransform panel)
        {
            foreach (LayoutGroup g in panel.GetComponentsInChildren<LayoutGroup>(true))
                g.enabled = false;
            foreach (ContentSizeFitter f in panel.GetComponentsInChildren<ContentSizeFitter>(true))
                f.enabled = false;

            var sliders = new System.Collections.Generic.List<Slider>();
            var labels = new System.Collections.Generic.List<Graphic>();
            foreach (string row in new[] { "Music", "Sfx" })
            {
                Transform sl = FindDeep(panel, row + "Slider");
                Transform lb = FindDeep(panel, row + "Label");
                if (sl != null && sl.GetComponent<Slider>() != null)
                    sliders.Add(sl.GetComponent<Slider>());
                if (lb != null && lb.GetComponent<Graphic>() != null)
                    labels.Add(lb.GetComponent<Graphic>());
            }
            sliders.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            labels.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));

            float w = panel.sizeDelta.x;
            float rowGap = 80f;
            float top = (sliders.Count - 1) * rowGap * 0.5f;
            float labelW = 130f;
            float left = -w * 0.5f + 75f;
            float sliderLeft = left + labelW + 15f;
            float sliderRight = w * 0.5f - 70f;

            for (int i = 0; i < sliders.Count; i++)
            {
                float y = top - i * rowGap;
                Transform s = sliders[i].transform;
                Place(s, new Vector2(0.5f, 0.5f), new Vector2((sliderLeft + sliderRight) * 0.5f, y), new Vector2(sliderRight - sliderLeft, 34f));
                Record(s);
                if (i < labels.Count)
                {
                    Graphic l = labels[i];
                    Place(l.transform, new Vector2(0.5f, 0.5f), new Vector2(left + labelW * 0.5f, y), new Vector2(labelW, 60f));
                    l.color = Ink;
                    if (l is TMP_Text tmp)
                    {
                        tmp.fontSize = 32;
                        tmp.enableAutoSizing = false;
                        tmp.fontStyle = FontStyles.Bold;
                        tmp.alignment = TextAlignmentOptions.MidlineLeft;
                    }
                    else if (l is Text txt)
                    {
                        txt.fontSize = 32;
                        txt.fontStyle = FontStyle.Bold;
                        txt.alignment = TextAnchor.MiddleLeft;
                    }
                    Record(l);
                    Record(l.transform);
                }
            }
        }

        // ---------- helpers ----------

        private static void StyleButton(Button button, float fontSize)
        {
            if (button == null)
                return;
            Sliced(button.GetComponent<Image>(), "ui_button", 1.2f);
            ColorBlock c = button.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1f, 0.9f, 0.62f);
            c.selectedColor = new Color(1f, 0.9f, 0.62f);
            c.pressedColor = new Color(0.82f, 0.66f, 0.48f);
            c.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
            c.colorMultiplier = 1f;
            c.fadeDuration = 0.08f;
            button.colors = c;
            button.transition = Selectable.Transition.ColorTint;
            foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                label.color = new Color(0.3f, 0.13f, 0.08f);
                label.fontStyle = FontStyles.Bold;
                label.fontSize = fontSize;
                label.alignment = TextAlignmentOptions.Center;
                var r = label.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = new Vector2(10f, 8f);
                r.offsetMax = new Vector2(-10f, -2f);
            }
            EditorUtility.SetDirty(button);
        }

        private static void Frame(Image image) => Sliced(image, "ui_wood_frame", 1.2f);

        private static void Sliced(Image image, string sprite, float multiplier)
        {
            if (image == null)
                return;
            image.sprite = Spr(sprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = multiplier;
            image.color = Color.white;
            EditorUtility.SetDirty(image);
        }

        private static void Place(Transform t, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = (RectTransform)t;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            return r;
        }

        private static void SetActive(Transform root, string name, bool on)
        {
            Transform t = root.Find(name);
            if (t != null)
                t.gameObject.SetActive(on);
        }

        private static void SetActiveDeep(Transform root, string name, bool on)
        {
            Transform t = FindDeep(root, name);
            if (t != null)
                t.gameObject.SetActive(on);
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }

        private static Sprite Spr(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + name + ".png");

        private static void ImportSprites()
        {
            var borders = new System.Collections.Generic.Dictionary<string, Vector4>
            {
                { "ui_wood_frame", new Vector4(28, 28, 28, 28) },
                { "ui_button", new Vector4(12, 12, 12, 12) },
                { "ui_track", new Vector4(7, 7, 7, 7) },
                { "ui_fill", new Vector4(7, 7, 7, 7) },
                { "ui_logo", Vector4.zero },
                { "ui_title_bg", Vector4.zero },
            };
            foreach (var pair in borders)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Sprites + pair.Key + ".png");
                if (importer == null)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 32f;
                importer.filterMode = pair.Key == "ui_logo" ? FilterMode.Bilinear : FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = 2048;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.spriteBorder = pair.Value;
                importer.SaveAndReimport();
            }
        }
    }
}
