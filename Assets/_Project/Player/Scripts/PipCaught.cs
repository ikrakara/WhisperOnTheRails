using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The guard caught Pip: the screen goes dark for a moment and he is back at the train.
    // It costs no health, only time (and the way there).
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipCaught : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel onPlayerCaught;
        [SerializeField, Tooltip("Where the guard brings him: in front of the train")] private Transform trainStop;
        [SerializeField] private Image curtain;
        [SerializeField] private HudBanner banner;
        [SerializeField] private Sprite guardPicture;
        [SerializeField] private float fadeTime = 0.35f;

        private PipMotor motor;
        private Coroutine routine;

        private void Awake() => motor = GetComponent<PipMotor>();

        private void OnEnable()
        {
            if (onPlayerCaught != null)
                onPlayerCaught.Raised += OnCaught;
        }

        private void OnDisable()
        {
            if (onPlayerCaught != null)
                onPlayerCaught.Raised -= OnCaught;
        }

        private void OnCaught()
        {
            if (routine == null && !motor.Locked)
                routine = StartCoroutine(BringBack());
        }

        private IEnumerator BringBack()
        {
            motor.Locked = true;
            banner.Show(guardPicture, "The guard got you!");
            curtain.gameObject.SetActive(true);
            yield return Fade(0f, 1f);
            transform.position = trainStop.position;
            yield return new WaitForSeconds(0.5f);
            yield return Fade(1f, 0f);
            curtain.gameObject.SetActive(false);
            motor.Locked = false;
            routine = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeTime; t += Time.deltaTime)
            {
                SetCurtain(Mathf.Lerp(from, to, t / fadeTime));
                yield return null;
            }
            SetCurtain(to);
        }

        private void SetCurtain(float alpha)
        {
            Color c = curtain.color;
            c.a = alpha;
            curtain.color = c;
        }
    }
}
