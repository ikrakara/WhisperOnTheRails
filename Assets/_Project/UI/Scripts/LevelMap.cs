using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // "The Night Line": the map with the stops of the mail train, shown after Play. A stop opens when the level before
    // it is finished (LevelProgress); until then it is grey, has a padlock and only shakes when somebody tries it.
    // Works with the mouse, the keyboard and a gamepad.
    public sealed class LevelMap : MonoBehaviour
    {
        [Serializable]
        private struct Stop
        {
            [Tooltip("Scene of the level")] public string scene;
            [Tooltip("This scene must be finished first; empty = always open")] public string needs;
            [Tooltip("What waits there, before the first try")] public string news;
            public Button button;
            public Image picture;
            public Image plate;
            public TMP_Text info;
            [Tooltip("The letter with the tick")] public GameObject done;
            public Sprite openPicture;
            public Sprite lockedPicture;
            public Sprite openPlate;
            public Sprite lockedPlate;
        }

        [SerializeField] private Stop[] stops;
        [SerializeField] private RectTransform card;
        [SerializeField, Tooltip("Shines behind the chosen stop")] private Image glow;
        [SerializeField] private Button playButton;
        [SerializeField] private Button backButton;
        [SerializeField, Tooltip("Selected again when the map closes")] private Button menuPlayButton;
        [SerializeField] private string lockedText = "Locked: finish Level 1 first";

        private int chosen;
        private bool leaving;
        private Vector2[] homes;

        private void Awake()
        {
            homes = new Vector2[stops.Length];
            for (int i = 0; i < stops.Length; i++)
            {
                int stop = i;
                homes[i] = stops[i].picture.rectTransform.anchoredPosition;
                stops[i].button.onClick.AddListener(() => Press(stop));
            }
            playButton.onClick.AddListener(() => Press(chosen));
            backButton.onClick.AddListener(Close);
        }

        public void Show()
        {
            gameObject.SetActive(true);
            leaving = false;
            chosen = 0;
            for (int i = 0; i < stops.Length; i++)
            {
                Draw(stops[i]);
                if (IsOpen(stops[i]))
                    chosen = i; // the newest open stop
            }
            Mark();
            StartCoroutine(Pop());
        }

        private static bool IsOpen(Stop stop) => string.IsNullOrEmpty(stop.needs) || LevelProgress.IsDone(stop.needs);

        private void Draw(Stop stop)
        {
            bool open = IsOpen(stop);
            bool done = LevelProgress.IsDone(stop.scene);
            stop.picture.sprite = open ? stop.openPicture : stop.lockedPicture;
            stop.plate.sprite = open ? stop.openPlate : stop.lockedPlate;
            stop.done.SetActive(done);
            int hearts = LevelProgress.BestHearts(stop.scene);
            stop.info.text = !open ? lockedText
                : done ? $"Best: {hearts} {(hearts == 1 ? "heart" : "hearts")}, {LevelProgress.Clock(LevelProgress.BestSeconds(stop.scene))} left"
                : stop.news;
        }

        private void Press(int stop)
        {
            if (leaving)
                return;
            if (!IsOpen(stops[stop]))
            {
                StartCoroutine(Shake(stop));
                return;
            }
            chosen = stop;
            Mark();
            leaving = true;
            SceneManager.LoadScene(stops[stop].scene);
        }

        private void Close()
        {
            if (leaving)
                return;
            gameObject.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(menuPlayButton.gameObject);
        }

        private void Mark() => glow.rectTransform.anchoredPosition = homes[chosen];

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keys != null && keys.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            {
                Close();
                return;
            }

            // The stop under the selection of the keyboard or the mouse grows a little and gets the light.
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            for (int i = 0; i < stops.Length; i++)
            {
                if (selected == stops[i].button.gameObject && IsOpen(stops[i]) && chosen != i)
                {
                    chosen = i;
                    Mark();
                }
                float goal = i == chosen ? 1.04f + 0.012f * Mathf.Sin(Time.unscaledTime * 3f) : 0.96f;
                Transform picture = stops[i].picture.transform;
                picture.localScale = Vector3.one * Mathf.Lerp(picture.localScale.x, goal, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            }
            Color light = glow.color;
            light.a = 0.55f + 0.12f * Mathf.Sin(Time.unscaledTime * 3f);
            glow.color = light;
        }

        private IEnumerator Pop()
        {
            for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                card.localScale = Vector3.one * Mathf.SmoothStep(0.9f, 1f, t / 0.22f);
                yield return null;
            }
            card.localScale = Vector3.one;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(stops[chosen].button.gameObject);
        }

        private IEnumerator Shake(int stop)
        {
            RectTransform picture = stops[stop].picture.rectTransform;
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                picture.anchoredPosition = homes[stop] + Vector2.right * (Mathf.Sin(t * 45f) * 12f * (1f - t / 0.35f));
                yield return null;
            }
            picture.anchoredPosition = homes[stop];
        }
    }
}
