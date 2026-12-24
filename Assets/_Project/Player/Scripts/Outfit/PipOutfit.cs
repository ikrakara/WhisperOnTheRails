using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Dresses Pip: the Animator picks the clip and PipAnimator the frame, then this shows it in the chosen look.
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

            string frame = look != null ? look.PickFrame(body.sprite.name) : body.sprite.name;
            Sprite dressed = data.Get(frame, wearsScarf);
            if (dressed != null && body.sprite != dressed)
                body.sprite = dressed;
        }
    }
}
