using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // Snow level only: when Pip has no snowballs left, Q makes him scoop snow from the ground with
    // his paws. A ball grows in front of him in three pats, then he puts it away. Walking off cancels it.
    // Snow is cold: after a scoop his paws must warm up first, and he can do it only a few times per level.
    [RequireComponent(typeof(AcornThrower))]
    [RequireComponent(typeof(PipMotor))]
    public sealed class SnowScoop : MonoBehaviour
    {
        [SerializeField] private Sprite snowball;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip packClip;
        [SerializeField, Tooltip("Snowballs he gets from one scoop")] private int amount = 2;
        [SerializeField, Tooltip("How many times he can scoop in one level")] private int maxScoops = 3;
        [SerializeField, Tooltip("Seconds until his paws are warm again")] private float coldTime = 15f;
        [SerializeField, Tooltip("Blue paw shown over Pip when his paws are too cold")] private Sprite coldBubble;
        [SerializeField, Tooltip("Snowball picture of the HUD: fills up while his paws warm up")] private Image hudIcon;
        [SerializeField, Tooltip("Seconds between two pats")] private float patTime = 0.3f;
        [SerializeField, Tooltip("Faster than this cancels the scoop")] private float maxSpeed = 0.8f;

        private const int Pats = 3;

        private AcornThrower thrower;
        private PipMotor motor;
        private PipInput input;
        private PipAnimator look;
        private bool wasEmpty;
        private bool scooping;
        private bool showingCold;
        private int scoops;
        private float warmAt;

        private void Awake()
        {
            thrower = GetComponent<AcornThrower>();
            motor = GetComponent<PipMotor>();
            input = GetComponent<PipInput>();
            look = GetComponent<PipAnimator>();
            if (hudIcon != null)
            {
                hudIcon.type = Image.Type.Filled;
                hudIcon.fillMethod = Image.FillMethod.Vertical;
            }
        }

        // After AcornThrower, so the press that threw the last ball does not start a scoop.
        private void LateUpdate()
        {
            bool empty = thrower.Count == 0;
            if (input.ThrowPressed && empty && wasEmpty && !scooping && CanScoop)
                StartCoroutine(PawsCold ? ShowCold() : Scoop());
            wasEmpty = empty;
            ShowOnHud(empty);
        }

        private bool PawsCold => scoops >= maxScoops || Time.time < warmAt;

        // The snowball in the HUD: blue and filling up while his paws are cold, dark when no scoop is left.
        private void ShowOnHud(bool empty)
        {
            if (hudIcon == null)
                return;
            bool cold = empty && PawsCold;
            bool used = scoops >= maxScoops;
            hudIcon.color = !cold ? Color.white : used ? new Color(0.35f, 0.42f, 0.6f) : new Color(0.55f, 0.75f, 1f);
            hudIcon.fillAmount = cold && !used ? 1f - Mathf.Clamp01((warmAt - Time.time) / coldTime) : 1f;
        }

        // His paws are too cold: he trembles and a blue paw appears over him.
        private IEnumerator ShowCold()
        {
            if (showingCold || coldBubble == null)
                yield break;
            showingCold = true;
            if (look != null)
                look.Shiver(0.8f);
            var bubble = new GameObject("ColdPaws").AddComponent<SpriteRenderer>();
            bubble.sprite = coldBubble;
            bubble.sortingLayerName = "Overlay";
            bubble.sortingOrder = 400;
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                bubble.transform.position = transform.position + Vector3.up * (1.6f + Mathf.Sin(t * 5f) * 0.05f);
                bubble.transform.localScale = Vector3.one * (1.5f * Mathf.Min(1f, t / 0.12f));
                yield return null;
            }
            Destroy(bubble.gameObject);
            showingCold = false;
        }

        private bool CanScoop => !motor.IsAirborne && !motor.IsStunned && motor.Velocity.magnitude <= maxSpeed;

        private IEnumerator Scoop()
        {
            scooping = true;
            var ball = new GameObject("ScoopedSnow").AddComponent<SpriteRenderer>();
            ball.sprite = snowball;
            ball.sortingLayerName = "Overlay";
            Vector3 ground = transform.position + new Vector3(motor.Facing.x < 0f ? -0.6f : 0.6f, 0.1f, 0f);
            ball.transform.position = ground;

            bool done = true;
            for (int i = 1; i <= Pats && done; i++)
            {
                ball.transform.localScale = Vector3.one * (0.5f + 0.35f * i);
                SnowPuff.Spawn(ground, snowball, 5, 1.6f);
                if (look != null)
                    look.Duck();
                if (audioSource != null && packClip != null)
                    audioSource.PlayOneShot(packClip);
                for (float t = 0f; t < patTime && done; t += Time.deltaTime)
                {
                    done = CanScoop;
                    yield return null;
                }
            }

            if (done)
            {
                // The ball hops from the ground into his bag.
                for (float t = 0f; t < 0.2f; t += Time.deltaTime)
                {
                    float k = t / 0.2f;
                    ball.transform.position = Vector3.Lerp(ground, transform.position + Vector3.up * 0.5f, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.4f);
                    yield return null;
                }
                thrower.AddAcorns(amount);
                scoops++;
                warmAt = Time.time + coldTime;
            }
            Destroy(ball.gameObject);
            scooping = false;
        }
    }
}
