using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // The story, the controls and what is new, as a few illustrated pop-up cards at the start of a level.
    // The game waits (time scale 0) until the last card is closed. Every level shows its own cards
    // once per run of the game, not again after a restart.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class IntroCards : MonoBehaviour
    {
        [Serializable]
        public struct Page
        {
            public string title;
            [TextArea] public string body;
            public Sprite left;
            public Sprite right;
            public Sprite middle;
            [Tooltip("Picture of the keys for this page (e.g. the E key)")] public Sprite keys;
        }

        [SerializeField] private Page[] pages;
        [SerializeField] private RectTransform card;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Image leftImage;
        [SerializeField] private Image rightImage;
        [SerializeField] private Image middleImage;
        [SerializeField] private Image keysImage;
        [SerializeField, Tooltip("One dot for every card; copied from the first")] private Image dot;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip pageSound;
        [SerializeField] private float popTime = 0.28f;

        private static readonly HashSet<string> Read = new HashSet<string>(); // levels whose cards were read

        private static readonly Color DotOn = new Color(0.6f, 0.12f, 0.18f);
        private static readonly Color DotOff = new Color(0.84f, 0.75f, 0.63f);
        private const float DotGap = 34f;

        private CanvasGroup group;
        private Image[] dots;

        // Raised when the last card closes and the game starts (the "Shh!" badge listens).
        public static event Action Finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetRead() => Read.Clear();

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f; // nobody sees the card before the first page is on it
            if (Read.Contains(gameObject.scene.name))
                gameObject.SetActive(false);
        }

        private IEnumerator Start()
        {
            MakeDots();
            yield return null; // let the game state start first, then hold time
            Time.timeScale = 0f;

            for (int i = 0; i < pages.Length; i++)
            {
                Show(i);
                group.alpha = 1f;
                yield return Pop();
                float shown = 0f;
                while (shown < 0.35f || !NextPressed())
                {
                    shown += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (audioSource != null && pageSound != null)
                    audioSource.PlayOneShot(pageSound);
            }

            Read.Add(gameObject.scene.name);
            Time.timeScale = 1f;
            Finished?.Invoke();
            for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.3f;
                yield return null;
            }
            gameObject.SetActive(false);
        }

        private void MakeDots()
        {
            dots = new Image[pages.Length];
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i] = i == 0 ? dot : Instantiate(dot, dot.transform.parent);
                dots[i].rectTransform.anchoredPosition = dot.rectTransform.anchoredPosition + Vector2.right * (DotGap * i);
            }
        }

        private void Show(int i)
        {
            Page page = pages[i];
            title.text = page.title;
            body.text = page.body;
            for (int d = 0; d < dots.Length; d++)
                dots[d].color = d == i ? DotOn : DotOff;
            SetImage(leftImage, page.left);
            SetImage(rightImage, page.right);
            SetImage(middleImage, page.middle);
            SetImage(keysImage, page.keys);
            float side = page.middle != null ? 290f : 180f;
            if (middleImage != null)
            {
                // A page with only a middle picture shows it big, across the card.
                bool wide = page.left == null && page.right == null;
                middleImage.rectTransform.sizeDelta = wide ? new Vector2(720f, 286f) : new Vector2(230f, 180f);
                middleImage.rectTransform.anchoredPosition = new Vector2(0f, wide ? 50f : 95f);
            }
            if (leftImage != null)
                leftImage.rectTransform.anchoredPosition = new Vector2(-side, leftImage.rectTransform.anchoredPosition.y);
            if (rightImage != null)
                rightImage.rectTransform.anchoredPosition = new Vector2(side, rightImage.rectTransform.anchoredPosition.y);
        }

        private static void SetImage(Image image, Sprite sprite)
        {
            if (image == null)
                return;
            image.gameObject.SetActive(sprite != null);
            image.sprite = sprite;
            if (sprite != null)
                image.preserveAspect = true;
        }

        // Scale from small to a little too big and back: a "pop".
        private IEnumerator Pop()
        {
            for (float t = 0f; t < popTime; t += Time.unscaledDeltaTime)
            {
                float k = t / popTime;
                float s = k < 0.7f ? Mathf.Lerp(0.6f, 1.06f, k / 0.7f) : Mathf.Lerp(1.06f, 1f, (k - 0.7f) / 0.3f);
                card.localScale = Vector3.one * s;
                yield return null;
            }
            card.localScale = Vector3.one;
        }

        private static bool NextPressed()
        {
            Keyboard k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
                return true;
            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
                return true;
            Gamepad pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);
        }
    }
}
