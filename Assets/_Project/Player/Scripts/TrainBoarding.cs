using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.UI;

namespace WhisperOnTheRails.Player
{
    // The door of the mail train. When every invitation is delivered and Pip steps in,
    // he boards, the train whistles and pulls away, the picture closes around it,
    // then OnPlayerBoardedTrain ends the level.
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
        [SerializeField, Tooltip("The round window closes in the last part of the departure")] private float closeTime = 0.9f;
        [SerializeField, Tooltip("L2: nobody boards without it (optional)")] private TrainTicket ticket;

        private const float RunSpeed = 4.6f;
        private const float HopIn = 0.5f;
        private const float HopTime = 0.25f;

        private bool boarded;

        private void OnTriggerEnter2D(Collider2D other) => TryBoard(other);
        private void OnTriggerStay2D(Collider2D other) => TryBoard(other); // also when he already stands here

        private void TryBoard(Collider2D other)
        {
            if (boarded || game == null || !game.AllDelivered || !other.TryGetComponent(out PipMotor motor))
                return;
            if (ticket != null && !ticket.IsTaken)
            {
                ticket.Remind();
                return;
            }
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
            bool closing = false;
            for (float t = 0f; t < departTime; t += Time.deltaTime)
            {
                train.position = start + Vector3.right * (t * t * 1.6f);
                if (!closing && t >= departTime - closeTime)
                {
                    closing = true;
                    StartCoroutine(IrisWipe.Close(TrainOnScreen, closeTime));
                }
                yield return null;
            }
            while (closing && !IrisWipe.IsClosed)
                yield return null;
            if (onPlayerBoardedTrain != null)
                onPlayerBoardedTrain.Raise();
        }

        private Vector2 TrainOnScreen()
        {
            Vector2 point = Camera.main.WorldToScreenPoint(train.position + new Vector3(-1.3f, 0.9f, 0f));
            return new Vector2(Mathf.Clamp(point.x, 0f, Screen.width), Mathf.Clamp(point.y, 0f, Screen.height));
        }
    }
}
