using System.Collections;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Opening shot: the mail train rolls into the station and brakes, and Pip hops out of the door and runs
    // onto the platform, away from us.
    // So the player sees where the game ends: back on this train before midnight.
    public sealed class TrainArrival : MonoBehaviour
    {
        [SerializeField] private Transform train;
        [SerializeField] private Transform door;
        [SerializeField] private GameObject pip;
        [SerializeField] private AudioSource audioSource;
        [SerializeField, Tooltip("Plays while the train rolls in")] private AudioClip arrivalClip;
        [SerializeField] private ParticleSystem steam;
        [SerializeField] private float rollDistance = 14f;
        [SerializeField] private float rollTime = 2.4f;
        [SerializeField, Tooltip("How far he hops out of the door")] private float hopDistance = 0.9f;
        [SerializeField] private float hopTime = 0.34f;
        [SerializeField] private float runSpeed = 4.6f;

        private void Awake()
        {
            if (train != null)
                rollDistance += train.gameObject.AddComponent<TrainCars>().Couple(); // a longer train starts farther away
        }

        private IEnumerator Start()
        {
            if (train == null || pip == null)
                yield break;

            var motor = pip.GetComponent<PipMotor>();
            var input = pip.GetComponent<PipInput>();
            var body = pip.GetComponent<Rigidbody2D>();
            SpriteRenderer[] sprites = pip.GetComponentsInChildren<SpriteRenderer>();
            Vector3 pipEnd = pip.transform.position;
            Vector3 trainEnd = train.position;

            SetControl(motor, input, body, false);
            foreach (SpriteRenderer s in sprites)
                s.enabled = false;
            train.position = trainEnd - new Vector3(rollDistance, 0f, 0f);
            if (steam != null)
                steam.Play();

            // Waits for the intro cards: they stop time one frame after the scene starts.
            yield return null;
            yield return null;
            while (Time.timeScale <= 0f)
                yield return null;

            if (audioSource != null && arrivalClip != null)
                audioSource.PlayOneShot(arrivalClip);
            for (float t = 0f; t < rollTime; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / rollTime, 3f); // ease out: the train brakes
                train.position = Vector3.Lerp(trainEnd - new Vector3(rollDistance, 0f, 0f), trainEnd, k);
                yield return null;
            }
            train.position = trainEnd;
            yield return new WaitForSeconds(0.4f);

            // First a hop out of the door, then he runs up the platform right in front of it.
            Vector3 pipStart = door != null ? door.position : pipEnd;
            if (door != null)
                pipEnd = new Vector3(door.position.x, pipEnd.y, pipEnd.z);
            foreach (SpriteRenderer s in sprites)
                s.enabled = true;
            var look = pip.GetComponent<PipAnimator>();
            var steps = pip.GetComponent<PipFootsteps>();
            yield return PipScene.Hop(pip.transform, look, pipStart, Vector3.MoveTowards(pipStart, pipEnd, hopDistance), hopTime);
            yield return PipScene.Run(pip.transform, look, steps, pipEnd, runSpeed);
            if (look != null)
                look.StopPerforming();
            pip.transform.position = pipEnd;
            SetControl(motor, input, body, true);
        }

        private static void SetControl(PipMotor motor, PipInput input, Rigidbody2D body, bool on)
        {
            if (motor != null)
                motor.enabled = on;
            if (input != null)
                input.enabled = on;
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.simulated = on;
            }
        }
    }
}
