using System.Collections;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Makes collisions and dashes felt: camera shake, dust, sound and a short flash. Also plays the hop sound.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipFeedback : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip bumpClip;
        [SerializeField] private AudioClip dashClip;
        [SerializeField] private AudioClip hopClip;
        [SerializeField] private float bumpShake = 0.18f;
        [SerializeField] private float dashShake = 0.06f;
        [SerializeField] private Color flashColor = new Color(1f, 0.55f, 0.55f, 1f);

        private PipMotor motor;
        private Coroutine flashRoutine;

        private void Awake() => motor = GetComponent<PipMotor>();

        private void OnEnable()
        {
            motor.Bumped += OnBumped;
            motor.Dashed += OnDashed;
            motor.Hopped += OnHopped;
        }

        private void OnDisable()
        {
            motor.Bumped -= OnBumped;
            motor.Dashed -= OnDashed;
            motor.Hopped -= OnHopped;
        }

        private void OnBumped(Vector2 point, float strength)
        {
            float k = Mathf.Clamp01(strength / motor.Data.dashSpeed);
            CameraFollow2D.Shake(bumpShake * (0.5f + k), 0.15f);
            EmitDust(point, 10);
            Play(bumpClip);
            if (flashRoutine != null)
                StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(Flash());
        }

        private void OnDashed()
        {
            CameraFollow2D.Shake(dashShake, 0.08f);
            EmitDust(transform.position, 6);
            Play(dashClip);
        }

        private void OnHopped() => Play(hopClip);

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
