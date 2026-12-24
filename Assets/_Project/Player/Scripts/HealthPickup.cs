using UnityEngine;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // Something that gives hearts back. It jumps out of a TreasureBox and lies on the ground until Pip walks over
    // it. With full health he leaves it there and can come back for it later.
    public sealed class HealthPickup : MonoBehaviour
    {
        [SerializeField, Tooltip("One heart = 10")] private int amount = 10;
        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private string takenText = "+1 heart!";
        [SerializeField] private string fullText = "Save it for later!";
        [SerializeField] private HudBanner banner;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip takeClip;
        [SerializeField] private float jumpTime = 0.5f;
        [SerializeField] private float jumpHeight = 0.9f;
        [SerializeField] private float reach = 0.7f;

        private Transform pip;
        private TrainDurability health;
        private Vector3 start;
        private Vector3 end;
        private float age;
        private bool saidFull;

        // Lands between the box and Pip, so it is always on free ground.
        public void JumpOut(Transform player)
        {
            pip = player;
            health = player.GetComponent<TrainDurability>();
            start = transform.position;
            end = Vector3.Lerp(start, player.position, 0.75f);
            age = 0f;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (pip == null)
                return;
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / jumpTime);
            float hover = k < 1f ? jumpHeight * 4f * k * (1f - k) : 0.06f * Mathf.Sin(age * 4f);
            transform.position = Vector3.Lerp(start, end, k) + Vector3.up * hover;
            if (age >= jumpTime + 0.25f && Vector2.Distance(pip.position, end) <= reach)
                Take();
        }

        private void Take()
        {
            if (!health.Heal(amount))
            {
                if (!saidFull)
                    banner.Show(picture.sprite, fullText);
                saidFull = true;
                return;
            }
            if (audioSource != null && takeClip != null)
                audioSource.PlayOneShot(takeClip);
            banner.Show(picture.sprite, takenText);
            gameObject.SetActive(false);
        }
    }
}
