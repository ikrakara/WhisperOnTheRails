using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // The extra task of L2: the lamp of the train signal is missing and the train may not leave in
    // the dark. Pip fetches it from the island in the frozen lake (only cracking ice floes lead
    // there), carries it back and hangs it on the signal post. TrainBoarding waits for IsLit.
    public sealed class SignalLamp : MonoBehaviour
    {
        private enum Stage { Lost, Carried, Lit }

        [SerializeField] private PipMotor pip;
        [SerializeField, Tooltip("The lamp itself; starts on the island")] private SpriteRenderer lamp;
        [SerializeField] private Light2D lampLight;
        [SerializeField] private SpriteRenderer post;
        [SerializeField] private Sprite postLit;
        [SerializeField] private Light2D postLight;
        [SerializeField] private float reach = 0.9f;
        [SerializeField] private float hangReach = 2.4f;

        [Header("Screen")]
        [SerializeField] private HudBanner banner;
        [SerializeField] private Sprite lampPicture;
        [SerializeField, Tooltip("Grey until Pip has the lamp")] private Image hudIcon;
        [SerializeField, Tooltip("Shows on the minimap where to go")] private Transform mapMarker;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip takeClip;
        [SerializeField] private AudioClip lightClip;

        private Stage stage = Stage.Lost;
        private Vector3 lampHome;
        private float announceAt;

        public bool IsLit => stage == Stage.Lit;
        public event Action Changed;

        private void Start()
        {
            lampHome = lamp.transform.position;
            postLight.enabled = false;
            hudIcon.color = new Color(0.6f, 0.62f, 0.72f, 0.75f);
            mapMarker.position = lampHome;
            announceAt = Time.time + 4f; // after the train has arrived
        }

        private void Update()
        {
            if (announceAt > 0f && Time.time >= announceAt)
            {
                announceAt = 0f;
                if (stage == Stage.Lost)
                    banner.Show(lampPicture, "The signal lamp is lost!");
            }

            float swing = Mathf.Sin(Time.time * 3f);
            Vector2 paws = pip.transform.position;
            switch (stage)
            {
                case Stage.Lost:
                    lamp.transform.position = lampHome + Vector3.up * (0.06f + 0.06f * swing);
                    lampLight.intensity = 1.1f + 0.25f * swing;
                    if (!pip.IsAirborne && Vector2.Distance(paws, lampHome) <= reach)
                        Take();
                    break;
                case Stage.Carried:
                    float side = pip.Facing.x < -0.05f ? -1f : 1f;
                    lamp.transform.position = pip.transform.position + new Vector3(0.42f * side, 0.3f, 0f);
                    lamp.transform.rotation = Quaternion.Euler(0f, 0f, 8f * swing);
                    if (Vector2.Distance(paws, post.transform.position) <= hangReach)
                        Hang();
                    break;
            }
        }

        private void Take()
        {
            stage = Stage.Carried;
            lamp.sortingLayerName = "Overlay";
            lamp.transform.localScale = Vector3.one * 0.8f;
            lampLight.intensity = 0.35f; // Pip carries a small light, not a sun
            hudIcon.color = Color.white;
            mapMarker.position = post.transform.position;
            Say("Bring it to the train!", takeClip);
        }

        private void Hang()
        {
            stage = Stage.Lit;
            lamp.gameObject.SetActive(false);
            post.sprite = postLit;
            postLight.enabled = true;
            mapMarker.gameObject.SetActive(false);
            Say("The signal is lit!", lightClip);
        }

        private void Say(string text, AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
            banner.Show(lampPicture, text);
            Changed?.Invoke();
        }
    }
}
