using System.Collections;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Snow level only: when Pip has no snowballs left, Q makes him scoop snow from the ground with
    // his paws. A ball grows in front of him in three pats, then he puts it away. Walking off cancels it.
    [RequireComponent(typeof(AcornThrower))]
    [RequireComponent(typeof(PipMotor))]
    public sealed class SnowScoop : MonoBehaviour
    {
        [SerializeField] private Sprite snowball;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip packClip;
        [SerializeField, Tooltip("Snowballs he gets from one scoop")] private int amount = 3;
        [SerializeField, Tooltip("Seconds between two pats")] private float patTime = 0.3f;
        [SerializeField, Tooltip("Faster than this cancels the scoop")] private float maxSpeed = 0.8f;

        private const int Pats = 3;

        private AcornThrower thrower;
        private PipMotor motor;
        private PipInput input;
        private PipAnimator look;
        private bool wasEmpty;
        private bool scooping;

        private void Awake()
        {
            thrower = GetComponent<AcornThrower>();
            motor = GetComponent<PipMotor>();
            input = GetComponent<PipInput>();
            look = GetComponent<PipAnimator>();
        }

        // After AcornThrower, so the press that threw the last ball does not start a scoop.
        private void LateUpdate()
        {
            bool empty = thrower.Count == 0;
            if (input.ThrowPressed && empty && wasEmpty && !scooping && CanScoop)
                StartCoroutine(Scoop());
            wasEmpty = empty;
        }

        private bool CanScoop => !motor.IsAirborne && !motor.IsStunned && motor.Velocity.magnitude <= maxSpeed;

        private IEnumerator Scoop()
        {
            scooping = true;
            var ball = new GameObject("ScoopedSnow").AddComponent<SpriteRenderer>();
            ball.sprite = snowball;
            ball.sortingLayerName = "Overlay";
            Vector3 ground = transform.position + new Vector3(motor.Facing.x < 0f ? -0.6f : 0.6f, 0.1f, 0f);
            ball.transform.position = ground;

            bool done = true;
            for (int i = 1; i <= Pats && done; i++)
            {
                ball.transform.localScale = Vector3.one * (0.5f + 0.35f * i);
                SnowPuff.Spawn(ground, snowball, 5, 1.6f);
                if (look != null)
                    look.Duck();
                if (audioSource != null && packClip != null)
                    audioSource.PlayOneShot(packClip);
                for (float t = 0f; t < patTime && done; t += Time.deltaTime)
                {
                    done = CanScoop;
                    yield return null;
                }
            }

            if (done)
            {
                // The ball hops from the ground into his bag.
                for (float t = 0f; t < 0.2f; t += Time.deltaTime)
                {
                    float k = t / 0.2f;
                    ball.transform.position = Vector3.Lerp(ground, transform.position + Vector3.up * 0.5f, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.4f);
                    yield return null;
                }
                thrower.AddAcorns(amount);
            }
            Destroy(ball.gameObject);
            scooping = false;
        }
    }
}
