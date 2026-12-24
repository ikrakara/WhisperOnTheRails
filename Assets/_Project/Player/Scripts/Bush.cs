using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A bush Pip can hide in. It wobbles and rustles when Pip goes in or out, and it keeps
    // rustling while he walks through it; going in without sneaking makes a small noise.
    // Reeds and thin bushes use it too: they only rustle and do not hide him.
    [RequireComponent(typeof(Collider2D))]
    public sealed class Bush : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private AudioSource rustle;
        [SerializeField] private float wobbleStrength = 0.08f;
        [SerializeField, Tooltip("Off: only a sound, no hiding place")] private bool hidesPip = true;

        private const float WalkPause = 0.4f;  // seconds between two rustles
        private const float SneakPause = 0.7f;
        private const float RunPause = 0.28f;

        private float wobble;
        private float nextRustle;
        private PipMotor inside;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PipHiding hiding))
                return;
            if (hidesPip)
                hiding.Enter();
            inside = other.GetComponent<PipMotor>();
            Rustle(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PipHiding hiding))
                return;
            if (hidesPip)
                hiding.Exit();
            Rustle(other);
            inside = null;
        }

        private void Rustle(Collider2D other)
        {
            PlayRustle();
            if (hidesPip && other.TryGetComponent(out PipMotor motor) && motor.State != PipState.Sneak
                && other.TryGetComponent(out PipNoise noise))
                noise.Emit(motor.Data.bushNoise, NoiseKind.Bush);
        }

        private void PlayRustle()
        {
            wobble = 1f;
            PipState state = inside != null ? inside.State : PipState.Walk;
            nextRustle = Time.time + (state == PipState.Run ? RunPause : state == PipState.Sneak ? SneakPause : WalkPause);
            if (rustle == null)
                return;
            rustle.pitch = Random.Range(0.88f, 1.14f);
            rustle.volume = state == PipState.Sneak ? 0.35f : state == PipState.Run ? 1f : 0.8f;
            rustle.Play();
        }

        private void Update()
        {
            if (inside != null && Time.time >= nextRustle && inside.Velocity.sqrMagnitude > 0.25f)
                PlayRustle();
            if (wobble <= 0f || visual == null)
                return;
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 2.5f);
            float s = Mathf.Sin(Time.time * 40f) * wobbleStrength * wobble;
            visual.localScale = new Vector3(1f + s, 1f - s, 1f);
        }
    }
}
