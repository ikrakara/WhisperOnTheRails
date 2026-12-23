using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Dresses Pip: the Animator picks the frame, then this shows the same frame in the chosen look.
    [DefaultExecutionOrder(10)] // after PipAnimator, which picks the view in the same frame
    public sealed class PipOutfit : MonoBehaviour
    {
        [SerializeField] private PipOutfitData data;
        [SerializeField, Tooltip("The SpriteRenderer the Animator drives")] private SpriteRenderer body;
        [SerializeField, Tooltip("On in the snow level: Pip also wears his scarf")] private bool wearsScarf;

        private PipAnimator look;

        private void Awake() => look = GetComponent<PipAnimator>();

        private void LateUpdate()
        {
            if (data == null || body == null || body.sprite == null)
                return;

            // Walking towards or away from the camera has pictures of its own, only in the outfit sheets.
            string frame = look != null && look.VerticalFrame != null ? look.VerticalFrame : body.sprite.name;
            Sprite dressed = data.Get(frame, wearsScarf);
            if (dressed != null && body.sprite != dressed)
                body.sprite = dressed;
        }
    }
}
