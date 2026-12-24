using System.Collections;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Makes collisions felt: camera shake, dust, sound and a short flash. Also plays the hop sound
    // and lets a little dust rise behind his paws when he walks on dry ground.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip bumpClip;
        [SerializeField] private AudioClip hopClip;
        [SerializeField] private float bumpShake = 0.18f;
        [SerializeField] private Color flashColor = new Color(1f, 0.55f, 0.55f, 1f);

        [SerializeField, Tooltip("Very light; fully transparent = no dust (snow)")] private Color stepDust = Color.clear;

        private PipMotor motor;
        private PipNoise noise;
        private Coroutine flashRoutine;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            noise = GetComponent<PipNoise>();
        }

        private void OnEnable()
        {
            motor.Bumped += OnBumped;
            motor.Hopped += OnHopped;
            noise.Stepped += OnStepped;
        }

        private void OnDisable()
        {
            motor.Bumped -= OnBumped;
            motor.Hopped -= OnHopped;
            noise.Stepped -= OnStepped;
        }

        private void OnBumped(Vector2 point, float strength)
        {
            float k = Mathf.Clamp01(strength / motor.Data.hardHitSpeed);
            CameraFollow2D.Shake(bumpShake * (0.5f + k), 0.15f);
            EmitDust(point, 10);
            Play(bumpClip);
            if (flashRoutine != null)
                StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
        }

        private void OnHopped() => Play(hopClip);

        private void OnStepped(PipState state, GroundSurface surface)
        {
            if (dust == null || stepDust.a <= 0f || state == PipState.Sneak)
                return;
            Vector2 back = -motor.Facing;
            for (int i = 0; i < 2; i++)
            {
                var puff = new ParticleSystem.EmitParams
                {
                    position = transform.position + (Vector3)(back * Random.Range(0.35f, 0.55f)),
                    velocity = back * Random.Range(0.1f, 0.35f) + Vector2.up * Random.Range(0.15f, 0.35f),
                    startColor = stepDust,
                    startSize = Random.Range(0.12f, 0.22f),
                    startLifetime = Random.Range(0.35f, 0.55f)
                };
                dust.Emit(puff, 1);
            }
        }

        private void EmitDust(Vector2 position, int count)
        {
            if (dust == null)
                return;
            dust.transform.position = position;
            dust.Emit(count);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }

        private IEnumerator Flash()
        {
            if (body == null)
                yield break;
            Color original = Color.white;
            body.color = flashColor;
            yield return new WaitForSeconds(0.08f);
            body.color = original;
            flashRoutine = null;
        }
    }
}
