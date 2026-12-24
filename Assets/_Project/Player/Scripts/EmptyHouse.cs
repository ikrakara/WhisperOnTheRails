using UnityEngine;
using UnityEngine.InputSystem;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A house where nobody waits for mail: its windows are dark and it has no mailbox. From far away
    // and on the map it looks like the others. Knocking here is only loud, and Hazel comes to look.
    [RequireComponent(typeof(Collider2D))]
    public sealed class EmptyHouse : MonoBehaviour
    {
        [SerializeField] private PipMotor pip;
        [SerializeField] private PipNoise noise;
        [SerializeField] private float knockNoise = 29f;
        [SerializeField] private HudBanner banner;
        [SerializeField] private Sprite picture;
        [SerializeField, Tooltip("Map icons; they vanish once Pip knows that nobody lives here")] private GameObject[] mapIcons;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip knock;

        private Collider2D area;
        private bool wasDown;
        private bool known;

        private void Awake() => area = GetComponent<Collider2D>();

        // The houses of L2 change places at every start (see HouseShuffle); the map icons come along.
        public void MoveTo(Vector3 place)
        {
            transform.position = place;
            foreach (GameObject icon in mapIcons)
                icon.transform.position = place;
        }

        private void Update()
        {
            bool down = (Keyboard.current != null && Keyboard.current.eKey.isPressed) ||
                        (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
            bool pressed = down && !wasDown;
            wasDown = down;
            if (!pressed || known || Time.timeScale == 0f || pip.Locked || !area.OverlapPoint(pip.transform.position))
                return;

            known = true;
            foreach (GameObject icon in mapIcons)
                icon.SetActive(false);
            if (audioSource != null && knock != null)
                audioSource.PlayOneShot(knock);
            noise.Emit(knockNoise, NoiseKind.Interact);
            banner.Show(picture, "Nobody is home!");
        }
    }
}
