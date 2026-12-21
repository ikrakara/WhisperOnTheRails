using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Flips a side-view sprite so the NPC faces the way it is walking (sprites are drawn facing right).
    public sealed class SpriteFacing : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer target;
        [SerializeField, Min(0f)] private float minStep = 0.002f;

        private float lastX;

        private void Reset()
        {
            target = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            lastX = transform.position.x;
        }

        private void LateUpdate()
        {
            float x = transform.position.x;
            float step = x - lastX;
            if (target != null && Mathf.Abs(step) > minStep)
                target.flipX = step < 0f;
            lastX = x;
        }
    }
}
