using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.AI
{
    // Marks the burrow an enemy NPC retreats to. Letters stolen by its Hazel are kept here;
    // the player takes all of them back at once (E next to the burrow, see BurrowBeacon).
    public sealed class Burrow : MonoBehaviour
    {
        [SerializeField, Tooltip("Raised once per letter the player takes back from this burrow.")]
        private VoidEventChannel onLetterReturned;

        private int storedLetters;

        public int StoredLetters => storedLetters;

        public void StoreLetter() => storedLetters++;

        public void GiveBack()
        {
            while (storedLetters > 0)
            {
                storedLetters--;
                if (onLetterReturned != null)
                    onLetterReturned.Raise();
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.75f, 0.2f, 1f);
            Gizmos.DrawWireSphere(transform.position, 0.18f);
        }
    }
}
