using UnityEngine;
using WhisperOnTheRails.AI;

namespace WhisperOnTheRails.Player
{
    // When Hazel has carried a stolen letter home: a bouncing envelope sign over her burrow
    // and a pulsing red dot on the minimap. Every fox has her own burrow, so only the burrow that
    // really keeps a letter shows them, and not before she has dropped it there. Hidden again once its letters are back.
    // Next to the burrow an E key appears: Pip presses it to take the letters.
    public sealed class BurrowBeacon : MonoBehaviour
    {
        [SerializeField] private LetterBag bag;
        [SerializeField, Tooltip("The burrow this sign stands on")] private Burrow burrow;
        [SerializeField] private SpriteRenderer sign;
        [SerializeField] private SpriteRenderer mapDot;
        [SerializeField, Tooltip("The E key over the burrow")] private GameObject hint;
        [SerializeField, Tooltip("How near Pip has to be to take the letters")] private float reach = 1.8f;

        private Vector3 signBase;
        private EnemyNPC owner; // the Hazel who lives here
        private PipInput input;
        private bool here;       // a stolen letter lies in this burrow

        private void Awake()
        {
            input = bag.GetComponent<PipInput>();
            if (sign != null)
                signBase = sign.transform.localPosition;
            foreach (EnemyNPC fox in FindObjectsByType<EnemyNPC>(FindObjectsSortMode.None))
                if (fox.HomeBurrow == burrow)
                    owner = fox;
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
            here = bag != null && bag.Stolen > 0 && burrow != null && burrow.StoredLetters > 0 &&
                        (owner == null || !owner.CarryingLetter);
            if (sign != null)
                sign.enabled = here;
            if (mapDot != null)
                mapDot.enabled = here;
        }

        private void TakeLetters()
        {
            bool near = here && Vector2.Distance(bag.transform.position, burrow.transform.position) <= reach;
            if (hint.activeSelf != near)
                hint.SetActive(near);
            if (near && Time.timeScale > 0f && input.InteractPressed)
                burrow.GiveBack();
        }

        private void Update()
        {
            Refresh(); // she may have just arrived with the letter
            TakeLetters();
            if (sign != null && sign.enabled)
                sign.transform.localPosition = signBase + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.3f;
            if (mapDot != null && mapDot.enabled)
                mapDot.transform.localScale = Vector3.one * (6f + Mathf.Sin(Time.time * 6f));
        }
    }
}
