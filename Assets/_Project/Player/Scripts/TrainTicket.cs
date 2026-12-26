using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // The reward for the last letter of L2: a snowman with a conductor's cap stands on the island in the frozen
    // lake and holds out a train ticket. Only cracking ice floes lead there, so Pip has to hop; next to the snowman
    // he takes it with E. TrainBoarding lets nobody in without the ticket.
    // The icon next to the snowballs is grey until he has it, then it is bright and gets a tick.
    public sealed class TrainTicket : MonoBehaviour
    {
        private enum Stage { Waiting, Ready, Taken }

        [SerializeField] private PipMotor pip;
        [SerializeField] private GameStateManager game;
        [SerializeField] private SpriteRenderer snowman;
        [SerializeField] private Sprite withTicket;
        [SerializeField] private Sprite emptyHand;
        [SerializeField, Tooltip("The E key over the snowman")] private GameObject hint;
        [SerializeField] private Light2D ticketLight;
        [SerializeField] private float reach = 1.25f;

        [Header("Screen")]
        [SerializeField] private HudBanner banner;
        [SerializeField, Tooltip("For the message")] private Sprite ticketPicture;
        [SerializeField, Tooltip("Grey until Pip has the ticket")] private Image hudIcon;
        [SerializeField, Tooltip("The green tick on the icon")] private Image hudTick;
        [SerializeField, Tooltip("Shows on the minimap where the ticket is")] private GameObject mapMarker;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip takeClip;

        private static readonly Color Missing = new Color(0.45f, 0.48f, 0.6f, 0.6f);

        private const float ReminderPause = 8f;

        private Stage stage = Stage.Waiting;
        private float nextReminder;
        private PipInput input;

        public bool IsTaken => stage == Stage.Taken;
        public event Action Changed;

        private void Awake()
        {
            input = pip.GetComponent<PipInput>();
            hint.SetActive(false);
            hudIcon.color = Missing;
            hudTick.enabled = false;
            Show(false);
        }

        private void Update()
        {
            if (stage == Stage.Waiting && game.AllDelivered)
            {
                stage = Stage.Ready;
                Show(true);
                banner.Show(ticketPicture, "Now get your ticket!");
            }
            if (stage != Stage.Ready)
                return;

            hudIcon.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 3f)); // reminds the player
            bool near = !pip.Locked && Vector2.Distance(pip.transform.position, snowman.transform.position) <= reach;
            if (hint.activeSelf != near)
                hint.SetActive(near);
            if (near && Time.timeScale > 0f && input.InteractPressed)
                Take();
        }

        // Pip stands at the train door without it.
        public void Remind()
        {
            if (Time.time < nextReminder)
                return;
            nextReminder = Time.time + ReminderPause;
            banner.Show(ticketPicture, "You need a ticket!");
            banner.Show(withTicket, "Snowman on the lake!");
        }

        private void Take()
        {
            stage = Stage.Taken;
            Show(false);
            hint.SetActive(false);
            hudIcon.color = Color.white;
            hudIcon.rectTransform.localScale = Vector3.one;
            hudTick.enabled = true;
            if (audioSource != null && takeClip != null)
                audioSource.PlayOneShot(takeClip);
            banner.Show(ticketPicture, "Ticket taken!");
            Changed?.Invoke();
        }

        private void Show(bool visible)
        {
            snowman.sprite = visible ? withTicket : emptyHand;
            ticketLight.enabled = visible;
            mapMarker.SetActive(visible);
        }
    }
}
