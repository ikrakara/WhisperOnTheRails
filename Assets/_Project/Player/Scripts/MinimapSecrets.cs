using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WhisperOnTheRails.Player
{
    // Keeps the enemies secret on the minimap: their pictures are on a layer this camera does not draw,
    // and their lights are switched off while it renders.
    [RequireComponent(typeof(Camera))]
    public sealed class MinimapSecrets : MonoBehaviour
    {
        [SerializeField, Tooltip("Lanterns of the guards and the glow of the foxes")] private Light2D[] lights;

        private Camera map;
        private float[] brightness;

        private void Awake()
        {
            map = GetComponent<Camera>();
            brightness = new float[lights.Length];
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Darken;
            RenderPipelineManager.endCameraRendering += Restore;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Darken;
            RenderPipelineManager.endCameraRendering -= Restore;
        }

        private void Darken(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != map)
                return;
            for (int i = 0; i < lights.Length; i++)
            {
                brightness[i] = lights[i].intensity;
                lights[i].intensity = 0f;
            }
        }

        private void Restore(ScriptableRenderContext context, Camera rendering)
        {
            if (rendering != map)
                return;
            for (int i = 0; i < lights.Length; i++)
                lights[i].intensity = brightness[i];
        }
    }
}
