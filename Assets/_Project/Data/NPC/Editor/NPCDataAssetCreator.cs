using UnityEditor;
using UnityEngine;

namespace WhisperOnTheRails.Data
{
    // Creates default NPCData assets for Mino and Hazel from the level tuning values.
    public static class NPCDataAssetCreator
    {
        private const string AssetFolder = "Assets/_Project/Data/NPC";

        [MenuItem("Tools/WhisperOnTheRails/NPC/Create Default NPC Data Assets")]
        public static void CreateDefaultAssets()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                Debug.LogError("Assets/_Project does not exist. Create project folders first.");
                return;
            }

            EnsureFolder("Assets/_Project/Data");
            EnsureFolder(AssetFolder);

            CreateMinoAsset();
            CreateHazelAsset();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Default NPCData assets created under Assets/_Project/Data/NPC.");
        }

        private static void CreateMinoAsset()
        {
            const string assetPath = AssetFolder + "/Mino_NPCData.asset";
            if (AssetDatabase.LoadAssetAtPath<NPCData>(assetPath) != null)
                return;

            NPCData asset = ScriptableObject.CreateInstance<NPCData>();
            asset.displayName = "Mino";
            asset.moveSpeed = 2f;
            asset.arriveDistance = 0.3f;
            asset.stuckTime = 1.5f;
            asset.repathInterval = 0.5f;
            asset.sightRange = 5f;
            asset.hideSpeedThreshold = 3f;
            asset.alertForgetTime = 2f;
            asset.quietTimeBeforeApproach = 2f;
            asset.hideSilenceTime = 3f;
            asset.loseSightTime = 3f;
            AssetDatabase.CreateAsset(asset, assetPath);
        }

        private static void CreateHazelAsset()
        {
            const string assetPath = AssetFolder + "/Hazel_NPCData.asset";
            if (AssetDatabase.LoadAssetAtPath<NPCData>(assetPath) != null)
                return;

            NPCData asset = ScriptableObject.CreateInstance<NPCData>();
            asset.displayName = "Hazel";
            asset.moveSpeed = 2.5f;
            asset.arriveDistance = 0.3f;
            asset.stuckTime = 1.5f;
            asset.repathInterval = 0.5f;
            asset.sightRange = 6f;
            asset.loseSightTime = 3f;
            asset.attackRange = 1.2f;
            asset.attackWindup = 0.35f;
            asset.damage = 10;
            asset.attackCooldown = 2f;
            asset.fleeHideTime = 3f;
            AssetDatabase.CreateAsset(asset, assetPath);
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string parent = System.IO.Path.GetDirectoryName(folderPath).Replace('\\', '/');
            string name = System.IO.Path.GetFileName(folderPath);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
