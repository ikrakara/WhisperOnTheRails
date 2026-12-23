using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Dresses Pip: the Animator picks the frame, then this shows the same frame in the chosen look.
    public sealed class PipOutfit : MonoBehaviour
    {
        [SerializeField] private PipOutfitData data;
        [SerializeField, Tooltip("The SpriteRenderer the Animator drives")] private SpriteRenderer body;
        [SerializeField, Tooltip("On in the snow level: Pip also wears his scarf")] private bool wearsScarf;

        private void LateUpdate()
        {
            if (data == null || body == null || body.sprite == null)
                return;

            Sprite dressed = data.Get(body.sprite.name, wearsScarf);
            if (dressed != null && body.sprite != dressed)
                body.sprite = dressed;
        }
    }
}
