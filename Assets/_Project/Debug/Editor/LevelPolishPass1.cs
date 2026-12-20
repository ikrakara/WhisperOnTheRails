using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.VFX;

namespace WhisperOnTheRails.DebugTools
{
    // Editor-only tool: in L1 and L2, adds CameraShake to the Main Camera and makes the HUD texts dark
    // so they read on the light background. Safe to run more than once.
    public static class LevelPolishPass1
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private static readonly Color HudTextColor = new Color(0.18f, 0.16f, 0.15f);

        [MenuItem("Tools/WhisperOnTheRails/Build/Polish 1 - HUD Text Color and Camera Shake (L1, L2)")]
        private static void Run()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Apply("L1");
            Apply("L2");
            EditorSceneManager.OpenScene($"{ScenesFolder}/MainMenu.unity");
            Debug.Log("[LevelPolishPass1] Done: CameraShake on Main Camera and dark HUD texts in L1 and L2.");
        }

        private static void Apply(string sceneName)
        {
            Scene scene = EditorSceneManager.OpenScene($"{ScenesFolder}/{sceneName}.unity");

            GameObject cameraGo = GameObject.Find("Main Camera");
            if (cameraGo != null)
            {
                CameraShake shake = cameraGo.GetComponent<CameraShake>();
                if (shake == null)
                {
                    shake = cameraGo.AddComponent<CameraShake>();
                }
                SerializedObject so = new SerializedObject(shake);
                so.FindProperty("onDamaged").objectReferenceValue = Asset<IntEventChannel>("OnDamaged");
                so.FindProperty("onEmergencyBrake").objectReferenceValue = Asset<VoidEventChannel>("OnEmergencyBrake");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            else
            {
                Debug.LogWarning($"[LevelPolishPass1] {sceneName}: no 'Main Camera' found.");
            }

            SetTextColor("TimeText", sceneName);
            SetTextColor("DeliveryText", sceneName);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void SetTextColor(string objectName, string sceneName)
        {
            GameObject go = GameObject.Find(objectName);
            TMP_Text text = go != null ? go.GetComponent<TMP_Text>() : null;
            if (text == null)
            {
                Debug.LogWarning($"[LevelPolishPass1] {sceneName}: '{objectName}' not found.");
                return;
            }
            text.color = HudTextColor;
            EditorUtility.SetDirty(text);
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
            Debug.LogWarning($"[LevelPolishPass1] Asset '{assetName}' ({typeof(T).Name}) not found.");
            return null;
        }
    }
}
