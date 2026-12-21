using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Top-down depth: things lower on the screen are drawn in front.
    // Static objects set their order once; moving ones keep updating.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SortByY : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private int offset;
        [SerializeField] private bool isStatic;

        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (pivot == null)
                pivot = transform;
            Apply();
            if (isStatic)
                enabled = false;
        }

        private void LateUpdate() => Apply();

        private void Apply()
        {
            spriteRenderer.sortingOrder = offset - Mathf.RoundToInt(pivot.position.y * 16f);
        }
    }
}
