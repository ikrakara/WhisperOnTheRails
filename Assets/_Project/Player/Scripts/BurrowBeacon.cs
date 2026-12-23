using UnityEngine;
using WhisperOnTheRails.AI;

namespace WhisperOnTheRails.Player
{
    // When Hazel steals a letter: a bouncing envelope sign over her burrow
    // and a pulsing red dot on the minimap. Every fox has her own burrow, so only the burrow that
    // really keeps a letter shows them. Hidden again once its letters are back.
    public sealed class BurrowBeacon : MonoBehaviour
    {
        [SerializeField] private LetterBag bag;
        [SerializeField, Tooltip("The burrow this sign stands on")] private Burrow burrow;
        [SerializeField] private SpriteRenderer sign;
        [SerializeField] private SpriteRenderer mapDot;

        private Vector3 signBase;

        private void Awake()
        {
            if (sign != null)
                signBase = sign.transform.localPosition;
        }

        private void OnEnable()
        {
            if (bag != null)
                bag.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (bag != null)
                bag.Changed -= Refresh;
        }

        private void Refresh()
        {
            bool here = bag != null && bag.Stolen > 0 && burrow != null && burrow.StoredLetters > 0;
            if (sign != null)
                sign.enabled = here;
            if (mapDot != null)
                mapDot.enabled = here;
        }

        private void Update()
        {
            if (sign != null && sign.enabled)
                sign.transform.localPosition = signBase + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.3f;
            if (mapDot != null && mapDot.enabled)
                mapDot.transform.localScale = Vector3.one * (6f + Mathf.Sin(Time.time * 6f));
        }
    }
}
