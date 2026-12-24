using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The door of the mail train. When every invitation is delivered and Pip steps in,
    // he boards, the train whistles and pulls away, then OnPlayerBoardedTrain ends the level.
    [RequireComponent(typeof(Collider2D))]
    public sealed class TrainBoarding : MonoBehaviour
    {
        [SerializeField] private GameStateManager game;
        [SerializeField] private VoidEventChannel onPlayerBoardedTrain;
        [SerializeField] private Transform train;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip whistle;
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private float departTime = 2.2f;
        [SerializeField, Tooltip("L2: the train waits for the signal lamp (optional)")] private SignalLamp signal;

        private const float RunSpeed = 4.6f;
        private const float HopIn = 0.5f;
        private const float HopTime = 0.25f;

        private bool boarded;

        private void OnTriggerEnter2D(Collider2D other) => TryBoard(other);
        private void OnTriggerStay2D(Collider2D other) => TryBoard(other); // also when he already stands here

        private void TryBoard(Collider2D other)
        {
            if (boarded || game == null || !game.AllDelivered || (signal != null && !signal.IsLit))
                return;
            if (!other.TryGetComponent(out PipMotor motor))
                return;
            boarded = true;
            StartCoroutine(Depart(motor.gameObject));
        }

        private IEnumerator Depart(GameObject pip)
        {
            // Pip runs to the door and hops in; nobody steers him any more.
            if (pip.TryGetComponent(out Rigidbody2D body))
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = false;
            }
            foreach (MonoBehaviour behaviour in pip.GetComponents<MonoBehaviour>())
                if (behaviour is PipInput || behaviour is PipMotor)
                    behaviour.enabled = false;

            var look = pip.GetComponent<PipAnimator>();
            Vector3 door = transform.position;
            Vector3 before = Vector3.MoveTowards(door, pip.transform.position, HopIn);
            yield return PipScene.Run(pip.transform, look, pip.GetComponent<PipFootsteps>(), before, RunSpeed);
            yield return PipScene.Hop(pip.transform, look, pip.transform.position, door, HopTime);
            foreach (SpriteRenderer sprite in pip.GetComponentsInChildren<SpriteRenderer>())
                sprite.enabled = false;

            if (audioSource != null && whistle != null)
                audioSource.PlayOneShot(whistle);
            if (steam != null)
                steam.Emit(30);
            CameraFollow2D.Shake(0.08f, 0.6f);

            Vector3 start = train.position;
            for (float t = 0f; t < departTime; t += Time.deltaTime)
            {
                train.position = start + Vector3.right * (t * t * 1.6f);
                yield return null;
            }
            if (onPlayerBoardedTrain != null)
                onPlayerBoardedTrain.Raise();
        }
    }
}
