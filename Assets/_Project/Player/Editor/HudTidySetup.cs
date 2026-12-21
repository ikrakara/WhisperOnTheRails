using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.PlayerEditor
{
    // One click: puts the old rail HUD and the Pip HUD into one clean top-left column.
    public static class HudTidySetup
    {
        [MenuItem("Tools/WhisperOnTheRails/Proto/Tidy HUD")]
        public static void Run()
        {
            GameObject uiCanvas = GameObject.Find("UI Canvas");
            GameObject protoHud = GameObject.Find("ProtoHud");
            if (protoHud == null)
            {
                Debug.LogWarning("[TidyHud] ProtoHud not found. Open L1 first.");
                return;
            }

            if (uiCanvas != null)
            {
                var scaler = uiCanvas.GetComponent<CanvasScaler>();
                if (scaler != null)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    scaler.matchWidthOrHeight = 1f;
                    EditorUtility.SetDirty(scaler);
                }

                // The objective line already shows "Invitations x/3".
                Transform delivery = Find(uiCanvas.transform, "DeliveryText");
                if (delivery != null)
                    delivery.gameObject.SetActive(false);

                // Health bar on top of the column.
                Transform bar = Find(uiCanvas.transform, "DurabilityBar");
                if (bar != null)
                    Place(bar as RectTransform, new Vector2(40f, -40f), new Vector2(320f, 22f));

                // Timer at the top center, readable.
                Transform time = Find(uiCanvas.transform, "TimeText");
                if (time != null)
                {
                    var rect = time as RectTransform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
                    rect.anchoredPosition = new Vector2(0f, -36f);
                    rect.sizeDelta = new Vector2(300f, 50f);
                    var text = time.GetComponent<TMP_Text>();
                    if (text != null)
                    {
                        text.fontSize = 32;
                        text.alignment = TextAlignmentOptions.Center;
                        text.color = new Color(1f, 0.95f, 0.85f, 1f);
                    }
                    EditorUtility.SetDirty(rect);
                }
            }

            Transform acorns = protoHud.transform.Find("Acorns");
            if (acorns != null)
                Place(acorns as RectTransform, new Vector2(40f, -74f), new Vector2(320f, 56f));

            Transform objective = protoHud.transform.Find("Objective");
            if (objective != null)
                Place(objective as RectTransform, new Vector2(40f, -142f), new Vector2(1100f, 44f));

            EditorSceneManager.MarkSceneDirty(protoHud.scene);
            EditorSceneManager.SaveScene(protoHud.scene);
            Debug.Log("[TidyHud] HUD tidied and scene saved.");
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            if (rect == null)
                return;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            EditorUtility.SetDirty(rect);
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name)
                    return t;
            return null;
        }
    }
}
