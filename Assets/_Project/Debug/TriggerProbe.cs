using UnityEngine;

namespace WhisperOnTheRails.DebugTools
{
    // Logs every trigger this object enters or leaves. Sandbox scenes only (grey train test).
    [DisallowMultipleComponent]
    public class TriggerProbe : MonoBehaviour
    {
        [SerializeField] private bool logExit = true;

        private void OnTriggerEnter2D(Collider2D other)
        {
            Log("entered", other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (logExit)
            {
                Log("left", other);
            }
        }

        private void Log(string verb, Collider2D other)
        {
            string layerName = LayerMask.LayerToName(other.gameObject.layer);
            Debug.Log($"[TriggerProbe] '{name}' {verb} trigger '{other.name}' (layer {layerName}) at t={Time.time:F2}", this);
        }
    }
}
