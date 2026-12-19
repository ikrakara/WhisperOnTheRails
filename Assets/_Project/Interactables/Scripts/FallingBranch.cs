using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Interactables
{
    // Hazard: a branch hangs above the rail and drops when the train comes close. Once it lies on the rail,
    // touching it deals damage unless the train is airborne (jump over it) or invulnerable.
    [RequireComponent(typeof(Collider2D))]
    public class FallingBranch : MonoBehaviour
    {
        private enum Phase { Waiting, Falling, OnRail, Broken }

        [SerializeField] private TrainAnchor anchor;
        [SerializeField, Min(0)] private int damage = 25;
        [SerializeField, Min(0f), Tooltip("Train distance that makes the branch drop")]
        private float dropDistance = 3f;
        [SerializeField, Min(0f)] private float dropHeight = 2f;
        [SerializeField, Min(0.05f)] private float fallDuration = 0.5f;

        private Collider2D hitCollider;
        private Vector3 restPosition;
        private Vector3 startPosition;
        private float fallTime;
        private Phase phase;

        private void Awake()
        {
            hitCollider = GetComponent<Collider2D>();
            hitCollider.enabled = false;
            restPosition = transform.position;
            startPosition = restPosition + Vector3.up * dropHeight;
            transform.position = startPosition;
        }

        private void Update()
        {
            if (phase == Phase.Waiting)
            {
                TrainRuntimeState train = anchor != null ? anchor.Train : null;
                if (train != null && Vector2.Distance(train.Position, restPosition) <= dropDistance)
                {
                    phase = Phase.Falling;
                }
            }
            else if (phase == Phase.Falling)
            {
                fallTime += Time.deltaTime;
                float t = Mathf.Min(1f, fallTime / fallDuration);
                transform.position = Vector3.Lerp(startPosition, restPosition, t * t);   // accelerating fall
                if (t >= 1f)
                {
                    phase = Phase.OnRail;
                    hitCollider.enabled = true;
                }
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (phase != Phase.OnRail)
            {
                return;
            }

            TrainRuntimeState train = other.GetComponentInParent<TrainRuntimeState>();
            if (train == null || train.IsAirborne)
            {
                return;
            }

            IDamageable target = train.Damageable;
            if (target != null)
            {
                target.TakeDamage(damage);
            }
            phase = Phase.Broken;
            gameObject.SetActive(false);
        }
    }
}
