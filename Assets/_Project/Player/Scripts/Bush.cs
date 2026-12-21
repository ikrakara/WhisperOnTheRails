using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A bush Pip can hide in. It wobbles and rustles when Pip goes in or out;
    // going in without sneaking makes a small noise.
    [RequireComponent(typeof(Collider2D))]
    public sealed class Bush : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField] private AudioSource rustle;
        [SerializeField] private float wobbleStrength = 0.08f;

        private float wobble;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PipHiding hiding))
                return;
            hiding.Enter();
            Rustle(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PipHiding hiding))
                return;
            hiding.Exit();
            Rustle(other);
        }

        private void Rustle(Collider2D other)
        {
            wobble = 1f;
            if (rustle != null)
                rustle.Play();
            if (other.TryGetComponent(out PipMotor motor) && motor.State != PipState.Sneak
                && other.TryGetComponent(out PipNoise noise))
                noise.Emit(motor.Data.bushNoise, NoiseKind.Bush);
        }

        private void Update()
        {
            if (wobble <= 0f || visual == null)
                return;
            wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 2.5f);
            float s = Mathf.Sin(Time.time * 40f) * wobbleStrength * wobble;
            visual.localScale = new Vector3(1f + s, 1f - s, 1f);
        }
    }
}
