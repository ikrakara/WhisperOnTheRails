using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.UI
{
    // The dark screen with a round window in a golden frame. It closes around the train at the end of a level and
    // opens again on the result card. It draws its own mesh, so the edge is sharp at every size.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IrisWipe : MaskableGraphic
    {
        private const int Steps = 96;
        private const float Far = 4000f;
        private const float Rim = 14f;
        private const float Soft = 2f;

        private static readonly Color Night = new Color(0.07f, 0.08f, 0.18f, 1f);
        private static readonly Color Ink = new Color(0.11f, 0.09f, 0.17f, 1f);
        private static readonly Color Gold = new Color(0.94f, 0.74f, 0.35f, 1f);

        private static IrisWipe current;

        private float radius;
        private Vector2 middle;
        private float opened;

        // True while the screen is dark: the result card opens it again.
        public static bool IsClosed => current != null && current.radius <= 0f;

        // Closes over the whole screen. The point may move, for example with the train.
        public static IEnumerator Close(Func<Vector2> screenPoint, float seconds)
        {
            if (current == null)
                current = Create();
            current.gameObject.SetActive(true);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                current.Look(screenPoint(), Mathf.Lerp(current.opened, 0f, 1f - (1f - k) * (1f - k)));
                yield return null;
            }
            current.Look(screenPoint(), 0f);
        }

        public static IEnumerator Open(float seconds)
        {
            if (current == null)
                yield break;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                current.Look(new Vector2(Screen.width, Screen.height) * 0.5f, Mathf.Max(1f, current.opened * k * k));
                yield return null;
            }
            current.gameObject.SetActive(false);
        }

        // On its own canvas above everything; it goes away with the scene.
        private static IrisWipe Create()
        {
            var screen = new GameObject("IrisWipe", typeof(Canvas), typeof(CanvasScaler));
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var iris = new GameObject("Iris", typeof(RectTransform)).AddComponent<IrisWipe>();
            iris.transform.SetParent(screen.transform, false);
            iris.raycastTarget = false;
            iris.opened = 1300f;
            return iris;
        }

        private void Look(Vector2 screenPoint, float newRadius)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform.parent, screenPoint, null, out middle);
            radius = newRadius;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (radius <= 0f)
            {
                Band(mesh, 0f, Far, Night, Night);
                return;
            }
            float r = radius;
            Color none = Ink;
            none.a = 0f;
            Band(mesh, r - Soft, r, none, Ink);
            Band(mesh, r, r + 3f, Ink, Ink);
            Band(mesh, r + 3f, r + 3f + Rim, Gold, Gold);
            Band(mesh, r + 3f + Rim, r + 6f + Rim, Ink, Ink);
            Band(mesh, r + 6f + Rim, Far, Night, Night);
        }

        private void Band(VertexHelper mesh, float inner, float outer, Color inside, Color outside)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i <= Steps; i++)
            {
                float angle = i * 2f * Mathf.PI / Steps;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(middle + way * Mathf.Max(0f, inner), inside, Vector4.zero);
                mesh.AddVert(middle + way * outer, outside, Vector4.zero);
            }
            for (int i = 0; i < Steps; i++)
            {
                int a = first + i * 2;
                mesh.AddTriangle(a, a + 1, a + 3);
                mesh.AddTriangle(a, a + 3, a + 2);
            }
        }
    }
}
