using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // When Pip walks behind a tree, the tree becomes see-through so he is never lost from view.
    [RequireComponent(typeof(Collider2D))]
    public sealed class CanopyFade : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;
        [SerializeField, Range(0f, 1f)] private float fadedAlpha = 0.45f;
        [SerializeField] private float fadeSpeed = 5f;

        private int inside;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<PipMotor>() != null)
                inside++;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PipMotor>() != null)
                inside = Mathf.Max(0, inside - 1);
        }

        private void Update()
        {
            if (sprite == null)
                return;
            Color color = sprite.color;
            float target = inside > 0 ? fadedAlpha : 1f;
            if (Mathf.Approximately(color.a, target))
                return;
            color.a = Mathf.MoveTowards(color.a, target, fadeSpeed * Time.deltaTime);
            sprite.color = color;
        }
    }
}
