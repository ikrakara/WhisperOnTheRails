using UnityEngine;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // A bush with ripe strawberries, Pip's favourite food. Next to it he presses E and eats them: that gives him
    // a heart back. The berries do not grow again, and with full health he leaves them for later.
    public sealed class BerryBush : MonoBehaviour
    {
        [SerializeField] private PipMotor pip;
        [SerializeField] private SpriteRenderer picture;
        [SerializeField, Tooltip("The bush without its strawberries")] private Sprite eatenPicture;
        [SerializeField, Tooltip("For the message")] private Sprite strawberry;
        [SerializeField, Tooltip("The E key over the bush")] private GameObject hint;
        [SerializeField, Tooltip("One heart = 10")] private int strength = 10;
        [SerializeField] private float reach = 1.8f;
        [SerializeField] private HudBanner banner;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip eatClip;

        private PipInput input;
        private TrainDurability health;

        private void Awake()
        {
            input = pip.GetComponent<PipInput>();
            health = pip.GetComponent<TrainDurability>();
            hint.SetActive(false);
        }

        private void Update()
        {
            bool near = !pip.Locked && Vector2.Distance(pip.transform.position, transform.position) <= reach;
            if (hint.activeSelf != near)
                hint.SetActive(near);
            if (near && Time.timeScale > 0f && input.InteractPressed)
                Eat();
        }

        private void Eat()
        {
            if (!health.Heal(strength))
            {
                banner.Show(strawberry, "Save them for later!");
                return;
            }
            picture.sprite = eatenPicture;
            hint.SetActive(false);
            if (audioSource != null && eatClip != null)
                audioSource.PlayOneShot(eatClip);
            banner.Show(strawberry, "Yummy! +1 heart!");
            enabled = false;
        }
    }
}
