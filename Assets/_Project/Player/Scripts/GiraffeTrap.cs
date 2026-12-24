using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A cheeky giraffe next to the road: when Pip comes close, it drops something on his head.
    // A red ring on the ground shows where it will land, so the player can run or hop out of it.
    // A hit makes Pip stumble and the thump is loud: Hazel and the badger come to look.
    public sealed class GiraffeTrap : MonoBehaviour
    {
        private enum Step { Waiting, Aiming, Falling, Resting }

        [SerializeField] private PipMotor pip;
        [SerializeField] private NoiseEventChannel onNoise;
        [SerializeField, Tooltip("How far it looks around its mouth")] private float sight = 3f;
        [SerializeField, Tooltip("How long the head goes down before it drops something")] private float aimTime = 0.45f;
        [SerializeField, Tooltip("Time to get out of the ring")] private float fallTime = 0.75f;
        [SerializeField] private float restTime = 4f;
        [SerializeField] private float hitRadius = 0.7f;
        [SerializeField] private float noiseRadius = 8f;
        [SerializeField, Tooltip("The ring lands a little ahead of a running Pip")] private float lead = 0.35f;

        [Header("Pictures")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite headUp;
        [SerializeField] private Sprite headDown;
        [SerializeField] private Transform mouth;
        [SerializeField] private SpriteRenderer drop;
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private Sprite puff;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip landClip;

        private Step step = Step.Waiting;
        private float timer;
        private Vector2 target;

        private void Start() => Hide();

        private void Update()
        {
            timer += Time.deltaTime;
            switch (step)
            {
                case Step.Waiting:
                    if (!pip.Locked && Vector2.Distance(pip.transform.position, mouth.position) <= sight)
                        Begin(Step.Aiming, headDown);
                    break;

                case Step.Aiming:
                    if (timer < aimTime)
                        break;
                    target = (Vector2)pip.transform.position + pip.Velocity * lead;
                    ring.transform.position = target;
                    ring.enabled = true;
                    drop.enabled = true;
                    Begin(Step.Falling, headDown);
                    MoveDrop(0f);
                    break;

                case Step.Falling:
                    float t = Mathf.Clamp01(timer / fallTime);
                    MoveDrop(t);
                    if (t >= 1f)
                        Land();
                    break;

                case Step.Resting:
                    if (timer >= restTime)
                        Begin(Step.Waiting, headUp);
                    break;
            }
        }

        private void Begin(Step next, Sprite picture)
        {
            step = next;
            timer = 0f;
            body.sprite = picture;
        }

        private void MoveDrop(float t)
        {
            Vector2 way = Vector2.Lerp(mouth.position, target, t);
            way.y += Mathf.Sin(t * Mathf.PI) * 1.1f; // a small arc out of the mouth
            drop.transform.SetPositionAndRotation(way, Quaternion.Euler(0f, 0f, 400f * t));
            ring.transform.localScale = Vector3.one * Mathf.Lerp(1.5f, 1f, t);
            ring.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.45f, 1f, t));
        }

        private void Land()
        {
            Hide();
            SnowPuff.Spawn(target, puff, 9, 2.4f);
            if (audioSource != null && landClip != null)
                audioSource.PlayOneShot(landClip);
            if (onNoise != null)
                onNoise.Raise(new NoiseEvent(target, noiseRadius, NoiseKind.AcornLand, gameObject));

            Vector2 paws = pip.transform.position;
            if (!pip.IsAirborne && !pip.Locked && Vector2.Distance(paws, target) <= hitRadius)
                pip.Bump(-pip.Facing * 4f, target, pip.Data.hardHitSpeed);
            Begin(Step.Resting, headUp);
        }

        private void Hide()
        {
            ring.enabled = false;
            drop.enabled = false;
        }
    }
}
