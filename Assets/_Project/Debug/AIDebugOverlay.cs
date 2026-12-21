using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.DebugTools
{
    // F1 AI debug overlay (works in builds). For every NPC in NpcDebugRegistry it draws, through INpcDebugSource only:
    // state label, detection circle, sight ray (green clear / red blocked), A* path, target cell and a REPATH flag.
    // A screen line shows the train: speed, noise radius, AIRBORNE, INVULNERABLE, JUMP BUFFERED, station.
    // Uses LineRenderer and TextMeshPro because Gizmos and Debug.DrawLine are not visible in builds.
    public class AIDebugOverlay : MonoBehaviour
    {
        private const float RepathLabelTime = 0.5f;

        [SerializeField] private NpcDebugRegistry registry;
        [SerializeField] private TrainAnchor anchor;
        [SerializeField, Tooltip("Sprite-Unlit-Default works")] private Material lineMaterial;
        [SerializeField, Tooltip("Screen text for the train line (top left)")] private TMP_Text trainLine;
        [SerializeField] private bool visibleOnStart;

        [Header("Look")]
        [SerializeField, Min(0.01f)] private float lineWidth = 0.08f;
        [SerializeField, Range(8, 96)] private int circleSegments = 40;
        [SerializeField] private Color detectColor = new Color(0.25f, 0.35f, 0.30f, 0.9f);
        [SerializeField] private Color noiseColor = new Color(0.64f, 0.34f, 0.23f, 0.8f);
        [SerializeField] private Color rayClearColor = new Color(0.2f, 0.75f, 0.3f);
        [SerializeField] private Color rayBlockedColor = new Color(0.85f, 0.2f, 0.2f);
        [SerializeField] private Color pathColor = new Color(0.25f, 0.45f, 0.85f);
        [SerializeField] private Color targetColor = new Color(0.95f, 0.65f, 0.15f);

        [Header("State labels")]
        [SerializeField, Tooltip("Camera that shows the level. Empty = Camera.main, looked up once in Awake.")]
        private Camera viewCamera;
        [SerializeField, Min(1f), Tooltip("Label font size at the reference camera size")]
        private float labelFontSize = 9f;
        [SerializeField, Min(0.1f), Tooltip("Orthographic size the font size is tuned for; larger cameras get larger labels, so the text keeps the same size on screen")]
        private float referenceOrthographicSize = 8f;
        [SerializeField, Min(0f), Tooltip("Font size of the train line (screen text). 0 = keep the size set on the text.")]
        private float trainLineFontSize = 40f;

        private class NpcVisual
        {
            public GameObject Root;
            public LineRenderer Detect;
            public LineRenderer Ray;
            public LineRenderer Path;
            public LineRenderer Target;
            public TextMeshPro Label;
            public float RepathLeft;
        }

        private readonly Dictionary<INpcDebugSource, NpcVisual> visuals = new Dictionary<INpcDebugSource, NpcVisual>();
        private readonly HashSet<INpcDebugSource> current = new HashSet<INpcDebugSource>();
        private readonly List<INpcDebugSource> stale = new List<INpcDebugSource>();

        private InputAction toggleAction;
        private bool visible;
        private LineRenderer noiseCircle;
        private TrainRuntimeState cachedTrain;
        private TrainJump trainJump;

        private void Awake()
        {
            InputActionAsset actions = InputSystem.actions;
            if (actions != null)
            {
                toggleAction = actions.FindAction("Debug/ToggleOverlay", true);
            }
            if (viewCamera == null)
            {
                viewCamera = Camera.main;   // once, not every frame
            }
            if (trainLine != null && trainLineFontSize > 0f)
            {
                trainLine.fontSize = trainLineFontSize;   // readable in the demo; set here so the scenes need no change
            }
            noiseCircle = CreateLine("TrainNoise", transform, noiseColor, true);
            SetVisible(visibleOnStart);
        }

        private void Update()
        {
            // Update also runs while paused, so F1 works on the pause screen.
            if (toggleAction != null && toggleAction.WasPressedThisFrame())
            {
                SetVisible(!visible);
            }
            if (!visible)
            {
                return;
            }

            UpdateTrain();
            UpdateNpcs();
        }

        private void SetVisible(bool value)
        {
            visible = value;
            foreach (NpcVisual visual in visuals.Values)
            {
                visual.Root.SetActive(value);
            }
            noiseCircle.gameObject.SetActive(value);
            if (trainLine != null)
            {
                trainLine.gameObject.SetActive(value);
            }
        }

        private void UpdateTrain()
        {
            TrainRuntimeState train = anchor != null ? anchor.Train : null;
            if (train == null)
            {
                noiseCircle.enabled = false;
                if (trainLine != null) { trainLine.text = "TRAIN  none"; }
                return;
            }

            if (train != cachedTrain)
            {
                cachedTrain = train;
                trainJump = train.GetComponent<TrainJump>();
            }

            noiseCircle.enabled = true;
            DrawCircle(noiseCircle, train.Position, train.NoiseRadius);

            if (trainLine == null)
            {
                return;
            }
            // Invariant culture: a decimal point on every PC (a Turkish Windows would otherwise print "0,0").
            string line = string.Format(CultureInfo.InvariantCulture, "SPEED {0:0.0}   NOISE {1:0.0}", train.CurrentSpeed, train.NoiseRadius);
            if (train.IsAirborne) { line += "   AIRBORNE"; }
            if (train.IsInvulnerable) { line += "   INVULNERABLE"; }
            if (trainJump != null && trainJump.ShowJumpBuffered) { line += "   JUMP BUFFERED"; }
            if (train.CurrentStation != null) { line += $"   STATION {train.CurrentStation.name}{(train.IsStopped ? " (stopped)" : "")}"; }
            trainLine.text = line;
        }

        private void UpdateNpcs()
        {
            current.Clear();
            if (registry != null)
            {
                IReadOnlyList<INpcDebugSource> sources = registry.Sources;
                for (int i = 0; i < sources.Count; i++)
                {
                    INpcDebugSource source = sources[i];
                    if ((source as UnityEngine.Object) == null)
                    {
                        continue;
                    }
                    current.Add(source);
                    if (!visuals.TryGetValue(source, out NpcVisual visual))
                    {
                        visual = CreateVisual(visuals.Count);
                        visuals.Add(source, visual);
                    }
                    UpdateVisual(visual, source);
                }
            }

            // Remove visuals of NPCs that were destroyed or left the registry.
            stale.Clear();
            foreach (INpcDebugSource key in visuals.Keys)
            {
                if (!current.Contains(key))
                {
                    stale.Add(key);
                }
            }
            foreach (INpcDebugSource key in stale)
            {
                Destroy(visuals[key].Root);
                visuals.Remove(key);
            }
        }

        private void UpdateVisual(NpcVisual visual, INpcDebugSource source)
        {
            DrawCircle(visual.Detect, source.DetectCenter, source.DetectRadius);

            Color rayColor = source.RayClear ? rayClearColor : rayBlockedColor;
            visual.Ray.startColor = rayColor;
            visual.Ray.endColor = rayColor;
            visual.Ray.positionCount = 2;
            visual.Ray.SetPosition(0, source.DetectCenter);
            visual.Ray.SetPosition(1, source.RayEnd);

            IReadOnlyList<Vector3> path = source.Path;
            int count = path != null ? path.Count : 0;
            visual.Path.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                visual.Path.SetPosition(i, path[i]);
            }

            Vector3 c = source.TargetCell;
            visual.Target.positionCount = 4;
            visual.Target.SetPosition(0, c + new Vector3(-0.5f, -0.5f, 0f));
            visual.Target.SetPosition(1, c + new Vector3(-0.5f, 0.5f, 0f));
            visual.Target.SetPosition(2, c + new Vector3(0.5f, 0.5f, 0f));
            visual.Target.SetPosition(3, c + new Vector3(0.5f, -0.5f, 0f));

            // RepathThisFrame is true for one frame only; the overlay keeps the flag readable for 0.5 s itself.
            if (source.RepathThisFrame)
            {
                visual.RepathLeft = RepathLabelTime;
            }
            visual.RepathLeft = Mathf.Max(0f, visual.RepathLeft - Time.unscaledDeltaTime);

            // World-space text shrinks on screen when the camera shows more of the world (L1 uses 11.25, the sandbox 8),
            // so the font size and the offset above the NPC grow with the camera size.
            float scale = LabelScale();
            visual.Label.fontSize = labelFontSize * scale;
            visual.Label.transform.position = source.DetectCenter + Vector3.up * (1.2f * scale);
            visual.Label.text = visual.RepathLeft > 0f ? source.StateName + "\nREPATH" : source.StateName;
        }

        private NpcVisual CreateVisual(int index)
        {
            GameObject root = new GameObject($"NpcVisual_{index}");
            root.transform.SetParent(transform, false);

            NpcVisual visual = new NpcVisual
            {
                Root = root,
                Detect = CreateLine("Detect", root.transform, detectColor, true),
                Ray = CreateLine("Ray", root.transform, rayClearColor, false),
                Path = CreateLine("Path", root.transform, pathColor, false),
                Target = CreateLine("Target", root.transform, targetColor, true)
            };

            GameObject labelGo = new GameObject("Label");
            labelGo.transform.SetParent(root.transform, false);
            TextMeshPro label = labelGo.AddComponent<TextMeshPro>();
            label.fontSize = labelFontSize;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.18f, 0.16f, 0.15f);
            label.sortingLayerID = SortingLayer.NameToID("Overlay");
            label.rectTransform.sizeDelta = new Vector2(12f, 4f);
            visual.Label = label;

            root.SetActive(visible);
            return visual;
        }

        private float LabelScale()
        {
            if (viewCamera == null || !viewCamera.orthographic)
            {
                return 1f;
            }
            return viewCamera.orthographicSize / referenceOrthographicSize;
        }

        private LineRenderer CreateLine(string objectName, Transform parent, Color color, bool loop)
        {
            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            LineRenderer line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = loop;
            line.positionCount = 0;
            line.startWidth = lineWidth;
            line.endWidth = lineWidth;
            line.startColor = color;
            line.endColor = color;
            line.sortingLayerName = "Overlay";
            if (lineMaterial != null)
            {
                line.sharedMaterial = lineMaterial;
            }
            return line;
        }

        private void DrawCircle(LineRenderer line, Vector3 center, float radius)
        {
            line.positionCount = circleSegments;
            float step = 2f * Mathf.PI / circleSegments;
            for (int i = 0; i < circleSegments; i++)
            {
                float angle = i * step;
                line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }
    }
}
