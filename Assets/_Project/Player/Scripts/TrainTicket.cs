using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The reward for the last letter of L2: a train ticket appears on the island in the frozen lake. Only
    // cracking ice floes lead there, so Pip has to hop. TrainBoarding lets nobody in without the ticket.
    // The icon next to the snowballs is grey until he has it, then it is bright and gets a tick.
    public sealed class TrainTicket : MonoBehaviour
    {
        private enum Stage { Waiting, OnIsland, Taken }

        [SerializeField] private PipMotor pip;
        [SerializeField] private GameStateManager game;
        [SerializeField, Tooltip("The ticket on the island")] private SpriteRenderer ticket;
        [SerializeField] private Light2D ticketLight;
        [SerializeField] private float reach = 0.9f;

        [Header("Screen")]
        [SerializeField] private HudBanner banner;
        [SerializeField, Tooltip("Grey until Pip has the ticket")] private Image hudIcon;
        [SerializeField, Tooltip("The green tick on the icon")] private Image hudTick;
        [SerializeField, Tooltip("Shows on the minimap where the ticket is")] private GameObject mapMarker;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip takeClip;

        private static readonly Color Missing = new Color(0.45f, 0.48f, 0.6f, 0.6f);

        private Stage stage = Stage.Waiting;
        private Vector3 home;

        public bool IsTaken => stage == Stage.Taken;
        public event Action Changed;

        private void Awake()
        {
            home = ticket.transform.position;
            hudIcon.color = Missing;
            hudTick.enabled = false;
            Show(false);
        }

        private void Update()
        {
            if (stage == Stage.Waiting && game.AllDelivered)
            {
                stage = Stage.OnIsland;
                Show(true);
            }
            if (stage != Stage.OnIsland)
                return;

            float swing = Mathf.Sin(Time.time * 3f);
            ticket.transform.position = home + Vector3.up * (0.06f + 0.06f * swing);
            hudIcon.rectTransform.localScale = Vector3.one * (1f + 0.08f * swing); // reminds the player
            if (!pip.IsAirborne && Vector2.Distance(pip.transform.position, home) <= reach)
                Take();
        }

        private void Take()
        {
            stage = Stage.Taken;
            Show(false);
            hudIcon.color = Color.white;
            hudIcon.rectTransform.localScale = Vector3.one;
            hudTick.enabled = true;
            if (audioSource != null && takeClip != null)
                audioSource.PlayOneShot(takeClip);
            banner.Show(ticket.sprite, "Ticket taken!");
            Changed?.Invoke();
        }

        private void Show(bool visible)
        {
            ticket.enabled = visible;
            ticketLight.enabled = visible;
            mapMarker.SetActive(visible);
        }
    }
}
