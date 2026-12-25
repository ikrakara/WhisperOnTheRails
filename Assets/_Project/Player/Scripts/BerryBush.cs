using UnityEngine;
using UnityEngine.Serialization;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // Food in the forest: a bush with ripe strawberries (L1) or a winter feeder with acorns and nuts (L2). Next to it
    // Pip presses E and eats: that gives him a heart back. It works once, and with full health he leaves it for later.
    // A closed feeder has nothing for him, see FeederLuck.
    public sealed class BerryBush : MonoBehaviour
    {
        [SerializeField] private PipMotor pip;
        [SerializeField] private SpriteRenderer picture;
        [SerializeField, Tooltip("The bush without its strawberries")] private Sprite eatenPicture;
        [SerializeField, Tooltip("Only for a feeder: the shutter is down")] private Sprite closedPicture;
        [SerializeField, Tooltip("Only for a feeder: its lantern burns while there is food")] private GameObject lamp;
        [SerializeField, Tooltip("For the message"), FormerlySerializedAs("strawberry")] private Sprite food;
        [SerializeField, Tooltip("The E key over the bush")] private GameObject hint;
        [SerializeField, Tooltip("One heart = 10")] private int strength = 10;
        [SerializeField] private float reach = 1.8f;
        [SerializeField] private HudBanner banner;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip eatClip;

        private PipInput input;
        private Vector3 pictureScale;
        private TrainDurability health;
        private float triedAt = -1f; // he wanted to eat, but his hearts are full

        private void Awake()
        {
            input = pip.GetComponent<PipInput>();
            health = pip.GetComponent<TrainDurability>();
            pictureScale = picture.transform.localScale;
            hint.SetActive(false);
        }

        // No food here today.
        public void Close()
        {
            picture.sprite = closedPicture;
            Finish();
        }

        private void Finish()
        {
            hint.SetActive(false);
            if (lamp != null)
                lamp.SetActive(false);
            enabled = false;
        }

        private void Update()
        {
            bool near = !pip.Locked && Vector2.Distance(pip.transform.position, transform.position) <= reach;
            if (hint.activeSelf != near)
                hint.SetActive(near);
            if (near && Time.timeScale > 0f && input.InteractPressed)
                Eat();
            if (triedAt >= 0f)
                Shake();
        }

        // He reaches for the food and leaves it there.
        private void Shake()
        {
            float age = Time.time - triedAt;
            float swing = age < 0.4f ? Mathf.Sin(age * 30f) * 0.08f * (1f - age / 0.4f) : 0f;
            picture.transform.localScale = new Vector3(pictureScale.x * (1f - swing), pictureScale.y * (1f + swing), pictureScale.z);
            if (age >= 0.4f)
                triedAt = -1f;
        }

        private void Eat()
        {
            if (!health.Heal(strength))
            {
                if (triedAt < 0f)
                    banner.Show(food, "Hearts are full! Save it for later!");
                triedAt = Time.time;
                return;
            }
            picture.transform.localScale = pictureScale;
            picture.sprite = eatenPicture;
            if (audioSource != null && eatClip != null)
                audioSource.PlayOneShot(eatClip);
            banner.Show(food, "Yummy! +1 heart!");
            Finish();
        }
    }
}
