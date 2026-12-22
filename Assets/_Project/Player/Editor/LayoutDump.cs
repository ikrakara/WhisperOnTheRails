using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace WhisperOnTheRails.PlayerEditor
{
    // Writes the L2 layout (object names and positions) and a top-down picture of the whole map
    // to Builds/Layout (git-ignored). Used to plan level changes.
    public static class LayoutDump
    {
        [MenuItem("Tools/WhisperOnTheRails/Proto/Dump L2 Layout")]
        public static void Run()
        {
            EditorSceneManager.SaveOpenScenes();
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/L2.unity", OpenSceneMode.Single);
            string dir = "Builds/Layout";
            Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            foreach (GameObject root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                Dump(sb, root.transform, 0);
            Bounds b = new Bounds(Vector3.zero, Vector3.zero);
            GameObject nav = GameObject.Find("NavGrid");
            var map = nav != null ? nav.GetComponentInChildren<Tilemap>(true) : null;
            if (map != null)
            {
                map.CompressBounds();
                b = map.localBounds;
                b.center = map.transform.TransformPoint(b.center);
                sb.AppendLine("NAV bounds " + b.min + " .. " + b.max + " cells " + map.cellBounds);
            }
            File.WriteAllText(dir + "/l2_layout.txt", sb.ToString());
            Shot(b, dir + "/l2_map.png");
            Debug.Log("[Layout] written to Builds/Layout");
        }

        private static void Dump(StringBuilder sb, Transform t, int depth)
        {
            if (depth > 3)
                return;
            if (t.GetComponent<RectTransform>() != null)
                return;
            var comps = new StringBuilder();
            foreach (Component c in t.GetComponents<Component>())
                if (c != null && !(c is Transform))
                    comps.Append(c.GetType().Name).Append(',');
            var sr = t.GetComponent<SpriteRenderer>();
            string spr = sr != null && sr.sprite != null ? " spr=" + sr.sprite.name : "";
            var col = t.GetComponent<Collider2D>();
            string cb = col != null ? " col=" + col.bounds.size.ToString("F1") + (col.isTrigger ? "T" : "") : "";
            sb.Append(new string(' ', depth * 2)).Append(t.name).Append(" @").Append(((Vector2)t.position).ToString("F1"))
              .Append(t.gameObject.activeInHierarchy ? "" : " (off)").Append(spr).Append(cb).Append(" [").Append(comps).AppendLine("]");
            int n = t.childCount;
            if (n > 25 && depth >= 1)
            {
                sb.Append(new string(' ', depth * 2 + 2)).Append("... ").Append(n).AppendLine(" children");
                return;
            }
            for (int i = 0; i < n; i++)
                Dump(sb, t.GetChild(i), depth + 1);
        }

        private static void Shot(Bounds b, string path)
        {
            if (b.size == Vector3.zero)
                b = new Bounds(Vector3.zero, new Vector3(80f, 50f, 0f));
            var go = new GameObject("LayoutCam");
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = b.extents.y + 1f;
            cam.aspect = b.size.x / b.size.y;
            cam.transform.position = new Vector3(b.center.x, b.center.y, -50f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            int h = 1200;
            int w = Mathf.RoundToInt(h * cam.aspect);
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
