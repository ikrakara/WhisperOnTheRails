using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.PlayerEditor
{
    // One click per level: adds PipOutfit to Pip in the open scene and connects it.
    // The scarf is switched on when the scene is L2. Running it again only refreshes the references.
    public static class PipOutfitSetup
    {
        private const string DataPath = "Assets/_Project/Player/Data/PipOutfitData.asset";
        private const string SnowScene = "L2";

        [MenuItem("Tools/WhisperOnTheRails/Player/Setup Pip Outfit In Open Scene")]
        public static void Run()
        {
            PipMotor pip = Object.FindFirstObjectByType<PipMotor>();
            PipAnimator look = pip != null ? pip.GetComponent<PipAnimator>() : null;
            Object body = look != null ? new SerializedObject(look).FindProperty("body").objectReferenceValue : null;
            PipOutfitData data = AssetDatabase.LoadAssetAtPath<PipOutfitData>(DataPath);
            if (body == null || data == null)
            {
                Debug.LogError("Setup Pip Outfit: open L1 or L2 first (Pip with his PipAnimator and " + DataPath + " are needed).");
                return;
            }

            PipOutfit outfit = pip.GetComponent<PipOutfit>();
            if (outfit == null)
                outfit = Undo.AddComponent<PipOutfit>(pip.gameObject);

            bool snow = pip.gameObject.scene.name == SnowScene;
            var so = new SerializedObject(outfit);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("body").objectReferenceValue = body;
            so.FindProperty("wearsScarf").boolValue = snow;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(pip.gameObject.scene);
            Debug.Log("Pip outfit is set up in " + pip.gameObject.scene.name + (snow ? " with the scarf." : "."), outfit);
        }
    }
}
