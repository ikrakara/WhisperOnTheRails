using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Marks a walkable hiding spot near cover for a shy NPC.
    public sealed class HidePoint : MonoBehaviour
    {
        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 1f);
            Gizmos.DrawWireSphere(transform.position, 0.18f);
        }
    }
}
