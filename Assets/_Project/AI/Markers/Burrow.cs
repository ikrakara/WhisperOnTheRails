using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Marks the burrow position where an enemy NPC retreats after an attack.
    public sealed class Burrow : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 1f);
            Gizmos.DrawWireSphere(transform.position, 0.18f);
        }
    }
}
