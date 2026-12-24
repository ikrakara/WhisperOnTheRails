using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Turns a side-view sprite so the NPC faces the way it is walking (sprites are drawn facing right).
    // The sprite gets narrow and wide again like a turning page. Other scripts may still set flipX
    // (for example a guard looking around): that is turned smoothly too.
    public sealed class SpriteFacing : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField, Min(0f)] private float minStep = 0.002f;
        [SerializeField, Min(0.01f)] private float turnTime = 0.18f;

        private float lastX;
        private float side = 1f;     // where the NPC wants to look: 1 = right, -1 = left
        private float turn = 1f;     // where the sprite is now
        private bool shownFlip;
        private float width = 1f;

        private void Reset()
        {
            target = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            lastX = transform.position.x;
            if (target == null)
                return;
            shownFlip = target.flipX;
            side = turn = shownFlip ? -1f : 1f;
            width = target.transform.localScale.x;
        }

        private void LateUpdate()
        {
            float x = transform.position.x;
            float step = x - lastX;
            lastX = x;
            if (target == null)
                return;
            if (target.flipX != shownFlip)
                side = target.flipX ? -1f : 1f; // someone else turned the sprite
            if (Mathf.Abs(step) > minStep)
                side = Mathf.Sign(step);

            turn = Mathf.MoveTowards(turn, side, 2f / turnTime * Time.deltaTime);
            shownFlip = turn < 0f;
            target.flipX = shownFlip;
            Vector3 scale = target.transform.localScale;
            scale.x = width * Mathf.Max(0.2f, Mathf.Abs(turn));
            target.transform.localScale = scale;
        }
    }
}
