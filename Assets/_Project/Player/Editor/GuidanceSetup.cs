using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.AI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // Adds the player guidance to the open forest level: story card, objective line,
    // edge arrow to the next station, thought bubbles over NPCs and delivery feedback.
    // Safe to run again.
    public static class GuidanceSetup
    {
        private const string Story =
            "Every year, on the night of the first snow, the forest folk hold the Lantern Festival.\n" +
            "The invitations come with the night mail train, and it leaves again at midnight.\n\n" +
            "You are Pip, the hedgehog postman. Bring every invitation to its shy owner,\n" +
            "quietly: noise scares them away, and Hazel the fox steals mail.\n" +
            "Sound lights up the dark forest, but it also tells everyone where you are.";

        [MenuItem("Tools/WhisperOnTheRails/Proto/Add Story And Guidance")]
        public static void Run()
        {
            PipPrototypeSetup.ImportSprites();
            GameObject pip = GameObject.Find("Pip");
            GameObject hud = GameObject.Find("ProtoHud");
            if (pip == null || hud == null)
            {
                Debug.LogError("[GuidanceSetup] Open the forest level first.");
                return;
            }

            AddBubbles();
            BuildUi(hud.transform, pip.transform);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[GuidanceSetup] Story card, arrow, bubbles and delivery feedback added. Scene saved.");
        }

        private static void AddBubbles()
        {
            foreach (NPCBase npc in Object.FindObjectsByType<NPCBase>(FindObjectsSortMode.None))
            {
                Transform old = npc.transform.Find("Bubble");
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
                var go = new GameObject("Bubble");
                go.transform.SetParent(npc.transform, false);
                go.transform.localScale = Vector3.one * 1.5f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "Overlay";
                sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
                NpcBubble bubble = npc.GetComponent<NpcBubble>();
                if (bubble == null)
                    bubble = npc.gameObject.AddComponent<NpcBubble>();
                PipPrototypeSetup.Set(bubble, "npc", npc);
                PipPrototypeSetup.Set(bubble, "bubble", sr);
                PipPrototypeSetup.Set(bubble, "letter", PipPrototypeSetup.LoadSprite("bubble_letter"));
                PipPrototypeSetup.Set(bubble, "question", PipPrototypeSetup.LoadSprite("bubble_question"));
                PipPrototypeSetup.Set(bubble, "heart", PipPrototypeSetup.LoadSprite("bubble_heart"));
                PipPrototypeSetup.Set(bubble, "alert", PipPrototypeSetup.LoadSprite("bubble_alert"));
            }
        }

        private static void BuildUi(Transform hud, Transform pip)
        {
            foreach (string n in new[] { "Objective", "GuideArrow", "Popup", "StoryCard" })
            {
                Transform old = hud.Find(n);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }

            // Objective line under the acorn counter.
            var objective = Rect("Objective", hud, new Vector2(0f, 1f), new Vector2(40f, -120f), new Vector2(1100f, 44f));
            objective.pivot = new Vector2(0f, 1f);
            var objectiveText = objective.gameObject.AddComponent<TextMeshProUGUI>();
            objectiveText.fontSize = 28;
            objectiveText.alignment = TextAlignmentOptions.MidlineLeft;
            objectiveText.color = new Color(1f, 0.95f, 0.85f);

            // Edge arrow (centered anchor, the guide moves it to the screen edge).
            var arrow = Rect("GuideArrow", hud, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
            var arrowImage = arrow.gameObject.AddComponent<Image>();
            arrowImage.sprite = PipPrototypeSetup.LoadSprite("guide_arrow");

            // Delivery popup.
            var popup = Rect("Popup", hud, new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(900f, 90f));
            var popupText = popup.gameObject.AddComponent<TextMeshProUGUI>();
            popupText.fontSize = 56;
            popupText.fontStyle = FontStyles.Bold;
            popupText.alignment = TextAlignmentOptions.Center;
            popupText.color = new Color(1f, 0.82f, 0.9f);

            // Story card: full screen, dark, on top.
            var card = Rect("StoryCard", hud, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            card.anchorMin = Vector2.zero;
            card.anchorMax = Vector2.one;
            card.sizeDelta = Vector2.zero;
            card.gameObject.AddComponent<Image>().color = new Color(0.06f, 0.05f, 0.1f, 0.93f);
            card.gameObject.AddComponent<CanvasGroup>();
            card.gameObject.AddComponent<StoryCard>();
            var title = Rect("Title", card, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(1400f, 100f)).gameObject.AddComponent<TextMeshProUGUI>();
            title.text = "The Night Mail";
            title.fontSize = 72;
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.Center;
            title.color = new Color(1f, 0.85f, 0.55f);
            var body = Rect("Body", card, new Vector2(0.5f, 0.48f), Vector2.zero, new Vector2(1500f, 330f)).gameObject.AddComponent<TextMeshProUGUI>();
            body.text = Story;
            body.fontSize = 32;
            body.alignment = TextAlignmentOptions.Center;
            body.color = new Color(0.95f, 0.92f, 0.98f);
            var press = Rect("Press", card, new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(900f, 60f)).gameObject.AddComponent<TextMeshProUGUI>();
            press.text = "Press any key";
            press.fontSize = 30;
            press.alignment = TextAlignmentOptions.Center;
            press.color = new Color(0.75f, 0.85f, 1f);

            // Guide and feedback logic.
            var stations = Object.FindObjectsByType<StationZone>(FindObjectsSortMode.None);
            ObjectiveGuide guide = hud.GetComponent<ObjectiveGuide>();
            if (guide == null)
                guide = hud.gameObject.AddComponent<ObjectiveGuide>();
            PipPrototypeSetup.Set(guide, "player", pip);
            PipPrototypeSetup.SetArray(guide, "stations", stations);
            PipPrototypeSetup.Set(guide, "arrow", arrow);
            PipPrototypeSetup.Set(guide, "objectiveText", objectiveText);

            DeliveryFeedback feedback = hud.GetComponent<DeliveryFeedback>();
            if (feedback == null)
                feedback = hud.gameObject.AddComponent<DeliveryFeedback>();
            AudioSource audio = hud.GetComponent<AudioSource>();
            if (audio == null)
                audio = PipPrototypeSetup.AddAudio(hud.gameObject, PipPrototypeSetup.sfxGroup);
            string[] channel = AssetDatabase.FindAssets("OnDeliveryCompleted t:IntEventChannel");
            if (channel.Length > 0)
                PipPrototypeSetup.Set(feedback, "onDeliveryCompleted", AssetDatabase.LoadAssetAtPath<IntEventChannel>(AssetDatabase.GUIDToAssetPath(channel[0])));
            PipPrototypeSetup.Set(feedback, "popup", popupText);
            PipPrototypeSetup.Set(feedback, "audioSource", audio);
            PipPrototypeSetup.Set(feedback, "chime", PipPrototypeSetup.Clip("deliver"));
            PipPrototypeSetup.Set(feedback, "player", pip);
            PipPrototypeSetup.Set(feedback, "heart", PipPrototypeSetup.LoadSprite("heart"));

            card.SetAsLastSibling();
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }
    }
}
