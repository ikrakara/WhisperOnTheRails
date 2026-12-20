using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Marks the station approach position for a recipient NPC.
    public sealed class ApproachPoint : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 1f);
            Gizmos.DrawWireSphere(transform.position, 0.18f);
        }
    }
}
