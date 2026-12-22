using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WhisperOnTheRails.AI;

namespace WhisperOnTheRails.Level
{
    // Adds SpriteFrameAnimator to every Mino, turtle and Hazel in the open scene and fills in their frames.
    // The kind comes from the NPC's NPCData name (Mino..., Turtle..., Hazel... or any EnemyNPC).
    // Any other NPC, or a Mino-data recipient with its own sprite (for example Mother Owl), is left untouched. Running it again only refreshes.
    public static class NpcAnimationSetup
    {
        private const string Art = "Assets/_Project/Art/Characters/";

        [MenuItem("Tools/WhisperOnTheRails/NPC/Setup Walk Animations In Open Scene")]
        private static void Run()
        {
            int count = 0;
            foreach (NPCBase npc in Object.FindObjectsByType<NPCBase>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string kind = Kind(npc);
                if (kind == null)
                {
                    Debug.Log(npc.name + ": no Mino/Turtle/Hazel data, left as it is.", npc);
                    continue;
                }

                SpriteRenderer body = FindBody(npc);
                if (body == null)
                {
                    Debug.LogWarning(npc.name + " has no body SpriteRenderer; skipped.", npc);
                    continue;
                }

                // A recipient that uses Mino's data but has its own look (e.g. Mother Owl) keeps its sprite.
                if (kind == "Mino" && body.sprite != null && !body.sprite.name.StartsWith("mino"))
                {
                    Debug.Log(npc.name + " uses its own sprite (" + body.sprite.name + "), left as it is.", npc);
                    continue;
                }

                SpriteFrameAnimator anim = npc.GetComponent<SpriteFrameAnimator>();
                if (anim == null)
                    anim = Undo.AddComponent<SpriteFrameAnimator>(npc.gameObject);

                SerializedObject so = new SerializedObject(anim);
                so.FindProperty("body").objectReferenceValue = body;
                so.FindProperty("npc").objectReferenceValue = npc;

                if (kind == "Hazel")
                {
                    SetFrames(so, "walkFrames", "Hazel/hazel_walk_1", "Hazel/hazel_walk_2");
                    SetFrames(so, "attackFrames", "Hazel/hazel_attack_1", "Hazel/hazel_attack_2");
                    so.FindProperty("hideFrame").objectReferenceValue = null;
                    so.FindProperty("walkFps").floatValue = 7f;
                }
                else if (kind == "Turtle")
                {
                    SetFrames(so, "walkFrames", "Turtle/turtle_walk_1", "Turtle/turtle_walk_2");
                    SetFrames(so, "attackFrames");
                    so.FindProperty("hideFrame").objectReferenceValue = Load("Turtle/turtle_hide");
                    so.FindProperty("walkFps").floatValue = 2.5f;
                    body.sprite = Load("Turtle/turtle_walk_1");
                }
                else
                {
                    SetFrames(so, "walkFrames", "Mino/mino_walk_1", "Mino/mino_walk_2");
                    SetFrames(so, "attackFrames");
                    so.FindProperty("hideFrame").objectReferenceValue = Load("Mino/mino_hide");
                    so.FindProperty("walkFps").floatValue = 6f;
                }

                so.ApplyModifiedProperties();
                count++;
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("Walk animations set on " + count + " NPC(s). Save the scene.");
        }

        // "Hazel", "Turtle", "Mino" or null (unknown NPC: do not touch it).
        private static string Kind(NPCBase npc)
        {
            if (npc is EnemyNPC)
                return "Hazel";
            SerializedProperty data = new SerializedObject(npc).FindProperty("data");
            string name = data != null && data.objectReferenceValue != null ? data.objectReferenceValue.name : "";
            if (name.StartsWith("Turtle"))
                return "Turtle";
            if (name.StartsWith("Mino"))
                return "Mino";
            return null;
        }

        // The NPC's own sprite: spriteRoot if set, otherwise the first renderer that is not the letter icon.
        private static SpriteRenderer FindBody(NPCBase npc)
        {
            SerializedProperty root = new SerializedObject(npc).FindProperty("spriteRoot");
            if (root != null && root.objectReferenceValue is Transform t && t.TryGetComponent(out SpriteRenderer fromRoot))
                return fromRoot;

            foreach (SpriteRenderer sr in npc.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.name != "LetterIcon")
                    return sr;
            return null;
        }

        private static void SetFrames(SerializedObject so, string field, params string[] names)
        {
            SerializedProperty array = so.FindProperty(field);
            array.arraySize = names.Length;
            for (int i = 0; i < names.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = Load(names[i]);
        }

        private static Sprite Load(string name)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (sprite == null)
                Debug.LogWarning("Sprite not found: " + Art + name + ".png");
            return sprite;
        }
    }
}
