using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.PlayerEditor
{
    // Redesigns the Level Complete and Victory cards in L1 and L2: a bigger wooden card with a
    // pixel-art picture (Pip back at the train / the Lantern Festival), the title on top,
    // the message under the picture and the buttons in a neat column inside the card.
    public static class EndPanelsSetup
    {
        private const string Sprites = "Assets/_Project/Proto/Sprites/";
        private static readonly Color Rose = new Color(0.62f, 0.18f, 0.25f);
        private static readonly Color Ink = new Color(0.36f, 0.18f, 0.12f);

        [MenuItem("Tools/WhisperOnTheRails/Proto/Redesign End Cards (Level Complete, Victory)")]
        public static void Run()
        {
            EditorSceneManager.SaveOpenScenes();
            foreach (string n in new[] { "win_level", "win_festival" })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(Sprites + n + ".png");
                if (importer == null)
                    continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
            foreach (string scene in new[] { "L1", "L2" })
            {
                var s = EditorSceneManager.OpenScene("Assets/_Project/Scenes/" + scene + ".unity", OpenSceneMode.Single);
                GameObject canvas = GameObject.Find("UI Canvas");
                if (canvas != null)
                {
                    Card(canvas.transform, "LevelCompletePanel", "Level Complete!", "win_level");
                    Card(canvas.transform, "VictoryPanel", "Victory!", "win_festival");
                }
                HouseWalls();
                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s);
            }
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/L1.unity", OpenSceneMode.Single);
            Debug.Log("[EndCards] Level Complete and Victory cards redesigned in L1 and L2.");
        }

        private static void Card(Transform canvas, string panelName, string title, string picture)
        {
            Transform panel = FindDeep(canvas, panelName);
            Transform box = panel != null ? panel.Find("Box") : null;
            if (box == null)
                return;
            var boxRect = (RectTransform)box;
            boxRect.anchorMin = boxRect.anchorMax = boxRect.pivot = new Vector2(0.5f, 0.5f);
            boxRect.anchoredPosition = Vector2.zero;
            boxRect.sizeDelta = new Vector2(800f, 800f);
            foreach (LayoutGroup g in box.GetComponentsInChildren<LayoutGroup>(true))
                g.enabled = false;
            foreach (ContentSizeFitter f in box.GetComponentsInChildren<ContentSizeFitter>(true))
                f.enabled = false;

            Transform old = box.Find("Picture");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            var texts = new List<TMP_Text>();
            foreach (TMP_Text t in box.GetComponentsInChildren<TMP_Text>(true))
                if (t.GetComponentInParent<Button>(true) == null)
                    texts.Add(t);
            texts.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));
            var buttons = new List<Button>(box.GetComponentsInChildren<Button>(true));
            buttons.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));

            if (texts.Count > 0)
            {
                TMP_Text t = texts[0];
                Top(t.rectTransform, 88f, new Vector2(700f, 80f));
                t.text = title;
                t.fontSize = 60;
                t.fontStyle = FontStyles.Bold;
                t.color = Rose;
                t.alignment = TextAlignmentOptions.Center;
                t.enableAutoSizing = false;
            }

            // Picture with a thin dark border.
            var border = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
            border.SetParent(box, false);
            Top(border, 265f, new Vector2(600f, 250f));
            border.gameObject.AddComponent<Image>().color = new Color(0.31f, 0.2f, 0.11f);
            border.SetSiblingIndex(1);
            var pic = new GameObject("Image", typeof(RectTransform)).GetComponent<RectTransform>();
            pic.SetParent(border, false);
            pic.anchorMin = Vector2.zero;
            pic.anchorMax = Vector2.one;
            pic.offsetMin = new Vector2(8f, 8f);
            pic.offsetMax = new Vector2(-8f, -8f);
            var img = pic.gameObject.AddComponent<Image>();
            img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Sprites + picture + ".png");
            img.raycastTarget = false;
            border.GetComponent<Image>().raycastTarget = false;

            for (int i = 1; i < texts.Count; i++)
            {
                TMP_Text t = texts[i];
                Top(t.rectTransform, 430f + (i - 1) * 46f, new Vector2(680f, 60f));
                t.fontSize = 36;
                t.fontStyle = FontStyles.Bold;
                t.color = Ink;
                t.alignment = TextAlignmentOptions.Center;
                t.enableAutoSizing = true;
                t.fontSizeMin = 22f;
                t.fontSizeMax = 36f;
            }

            float y = buttons.Count >= 3 ? 515f : 550f;
            foreach (Button b in buttons)
            {
                // Buttons may sit in their own container: place them by the card's own coordinates.
                var br = (RectTransform)b.transform;
                br.anchorMin = br.anchorMax = br.pivot = new Vector2(0.5f, 0.5f);
                br.sizeDelta = new Vector2(400f, 74f);
                br.position = box.TransformPoint(new Vector3(0f, boxRect.rect.height * 0.5f - y, 0f));
                y += 86f;
                // The label fills the button again (an earlier pass had moved it out).
                TMP_Text label = b.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    RectTransform lr = label.rectTransform;
                    lr.anchorMin = Vector2.zero;
                    lr.anchorMax = Vector2.one;
                    lr.pivot = new Vector2(0.5f, 0.5f);
                    lr.offsetMin = lr.offsetMax = Vector2.zero;
                    lr.anchoredPosition = Vector2.zero;
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableAutoSizing = false;
                    label.fontSize = 34;
                    label.fontStyle = FontStyles.Bold;
                    label.color = new Color(0.24f, 0.12f, 0.06f);
                    label.gameObject.SetActive(true);
                }
            }
        }

        // Pip (and the NPCs) walked through the cottages: give each cottage a solid base,
        // on the same layer as the trees so the A* grid also treats it as a wall.
        private static void HouseWalls()
        {
            GameObject stations = GameObject.Find("Stations");
            if (stations == null)
                return;
            int layer = 0;
            GameObject world = GameObject.Find("World");
            if (world != null)
                foreach (Transform t in world.transform)
                    if (t.name == "Tree")
                    {
                        layer = t.gameObject.layer;
                        break;
                    }
            foreach (Transform t in stations.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Cottage")
                    continue;
                t.gameObject.layer = layer;
                var box = t.GetComponent<BoxCollider2D>();
                if (box == null)
                    box = t.gameObject.AddComponent<BoxCollider2D>();
                box.isTrigger = false;
                box.size = new Vector2(2.0f, 0.8f);
                box.offset = new Vector2(0f, -0.35f);
            }
        }

        // Anchors to the top middle of the card; yCenter is the distance from the top to the middle.
        private static void Top(RectTransform r, float yCenter, Vector2 size)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = new Vector2(0f, -yCenter);
            r.sizeDelta = size;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }
    }
}
