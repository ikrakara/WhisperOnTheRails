using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // When Hazel steals a letter: a bouncing "Your letter is here!" sign over her burrow
    // and a pulsing red dot on the minimap. All hidden again once every letter is back.
    public sealed class BurrowBeacon : MonoBehaviour
    {
        [SerializeField] private LetterBag bag;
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
            int stolen = bag != null ? bag.Stolen : 0;
            if (sign != null)
                sign.enabled = stolen > 0;
            if (mapDot != null)
                mapDot.enabled = stolen > 0;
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
