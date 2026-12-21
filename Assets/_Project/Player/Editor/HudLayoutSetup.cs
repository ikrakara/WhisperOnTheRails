using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WhisperOnTheRails.PlayerEditor
{
    // Moves the prototype HUD pieces so they do not overlap the main HUD
    // (durability top left, timer top centre, deliveries top right):
    // acorns go bottom left, the noise meter bottom right, the objective line under the durability bar.
    public static class HudLayoutSetup
    {
        [MenuItem("Tools/WhisperOnTheRails/Proto/Fix HUD Layout")]
        public static void Run()
        {
            GameObject hud = GameObject.Find("ProtoHud");
            if (hud == null)
            {
                Debug.LogError("[HudLayout] ProtoHud not found.");
                return;
            }
            Place(hud.transform, "Acorns", new Vector2(0f, 0f), new Vector2(40f, 120f), new Vector2(0f, 0f));
            Place(hud.transform, "NoisePanel", new Vector2(1f, 0f), new Vector2(-40f, 120f), new Vector2(1f, 0f));
            Place(hud.transform, "Objective", new Vector2(0f, 1f), new Vector2(40f, -100f), new Vector2(0f, 1f));
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("[HudLayout] HUD layout fixed and scene saved.");
        }

        private static void Place(Transform hud, string name, Vector2 anchor, Vector2 position, Vector2 pivot)
        {
            var rect = hud.Find(name) as RectTransform;
            if (rect == null)
                return;
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            EditorUtility.SetDirty(rect);
        }
    }
}
