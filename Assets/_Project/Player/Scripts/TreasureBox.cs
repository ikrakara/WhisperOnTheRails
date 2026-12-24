using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // A hidden chest (L1) or a pile of presents (L2). Next to it Pip opens it with E. A chest
    // has a potion in it or is empty (see BoxLuck), a present has a potion or a strawberry. Opening it makes a noise,
    // so it is a small risk. Several presents can stand together: only the nearest one shows its E key.
    public sealed class TreasureBox : MonoBehaviour
    {
        [SerializeField] private PipMotor pip;
        [SerializeField] private SpriteRenderer picture;
        [SerializeField] private Sprite openPicture;
        [SerializeField, Tooltip("Open and nothing in it; only for boxes that can be empty")] private Sprite emptyPicture;
        [SerializeField, Tooltip("The E key over the box")] private GameObject hint;
        [SerializeField, Tooltip("A small glint that gives the box away")] private SpriteRenderer glint;
        [SerializeField, Tooltip("Leave it out if there is never a strawberry in it")] private HealthPickup berry;
        [SerializeField] private HealthPickup potion;
        [SerializeField, Range(0f, 1f), Tooltip("How often the find is a potion and not a strawberry")] private float potionChance = 0.35f;
        [SerializeField] private float reach = 1.3f;
        [SerializeField] private HudBanner banner;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip openClip;

        // Set by BoxLuck before the level starts.
        public bool IsEmpty { get; set; }

        private static readonly List<TreasureBox> Closed = new List<TreasureBox>();

        private PipInput input;
        private PipNoise noise;
        private float openedAt = -1f; // still closed

        private void Awake()
        {
            input = pip.GetComponent<PipInput>();
            noise = pip.GetComponent<PipNoise>();
            hint.SetActive(false);
            if (berry != null)
                berry.gameObject.SetActive(false);
            potion.gameObject.SetActive(false);
        }

        private void OnEnable() => Closed.Add(this);
        private void OnDisable() => Closed.Remove(this);

        private float DistanceToPip => Vector2.Distance(pip.transform.position, transform.position);

        private bool IsNearest()
        {
            foreach (TreasureBox other in Closed)
                if (other != this && other.DistanceToPip < DistanceToPip)
                    return false;
            return true;
        }

        private void Update()
        {
            if (openedAt >= 0f)
            {
                Wobble();
                return;
            }

            float shine = Mathf.Max(0f, Mathf.Sin(Time.time * 1.6f + transform.position.x) - 0.6f) / 0.4f; // now and then
            glint.color = new Color(1f, 1f, 1f, shine);
            bool near = !pip.Locked && DistanceToPip <= reach && IsNearest();
            if (hint.activeSelf != near)
                hint.SetActive(near);
            if (near && Time.timeScale > 0f && input.InteractPressed)
                Open();
        }

        private void Open()
        {
            openedAt = Time.time;
            Closed.Remove(this);
            picture.sprite = IsEmpty ? emptyPicture : openPicture;
            hint.SetActive(false);
            glint.enabled = false;
            if (audioSource != null && openClip != null)
                audioSource.PlayOneShot(openClip);
            noise.Emit(pip.Data.openNoise, NoiseKind.Interact);

            if (IsEmpty)
            {
                banner.Show(emptyPicture, "Empty!");
                return;
            }
            HealthPickup find = berry == null || Random.value < potionChance ? potion : berry;
            find.JumpOut(pip.transform);
        }

        // The box jumps a little when it opens.
        private void Wobble()
        {
            float age = Time.time - openedAt;
            float swing = age < 0.4f ? Mathf.Sin(age * 30f) * 0.12f * (1f - age / 0.4f) : 0f;
            picture.transform.localScale = new Vector3(1f - swing, 1f + swing, 1f);
        }
    }
}
