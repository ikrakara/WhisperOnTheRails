using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A pile of dry leaves: Pip's paws throw leaves up when he steps into it and with every few steps on it.
    // Running throws many, sneaking only a few. The noise itself comes from GroundSurface.
    [RequireComponent(typeof(Collider2D))]
    public sealed class LeafKick : MonoBehaviour
    {
        [SerializeField] private Sprite leaf;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip kickClip;
        [SerializeField, Tooltip("Leaves thrown up by his first step into the pile")] private int firstLeaves = 12;
        [SerializeField, Tooltip("Distance he walks between two kicks")] private float kickDistance = 0.7f;

        private PipMotor pip;
        private Vector2 lastKick;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PipMotor motor))
                return;
            pip = motor;
            Kick(motor.State == PipState.Sneak ? firstLeaves / 3 : firstLeaves);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (pip != null && other.gameObject == pip.gameObject)
                pip = null;
        }

        private void Update()
        {
            if (pip == null || pip.IsAirborne || Vector2.Distance(pip.transform.position, lastKick) < kickDistance)
                return;
            Kick(pip.State == PipState.Run ? 7 : pip.State == PipState.Sneak ? 1 : 4);
        }

        private void Kick(int leaves)
        {
            lastKick = pip.transform.position;
            bool running = pip.State == PipState.Run, sneaking = pip.State == PipState.Sneak;
            LeafPuff.Spawn(lastKick, leaf, leaves, running ? 3.4f : sneaking ? 1.4f : 2.5f, pip.Velocity * 0.25f);
            if (audioSource == null || kickClip == null)
                return;
            audioSource.pitch = Random.Range(0.9f, 1.12f);
            audioSource.PlayOneShot(kickClip, running ? 1f : sneaking ? 0.25f : 0.7f);
        }
    }
}
