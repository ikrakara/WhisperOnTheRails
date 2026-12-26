using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.UI
{
    // The blue card next to "Level Complete!": it shows the next level, and after the first win its padlock springs
    // open and falls off. Made by LevelEndShow; pictures: Resources/EndCards. Runs on unscaled time.
    public sealed class NextStopCard : MonoBehaviour
    {
        private const string Folder = "EndCards/";
        private const float Outside = 1300f;
        private const float Inside = 575f;
        private const int Sparkles = 14;

        private static readonly Vector2 PicturePlace = new Vector2(0f, 77f);
        private static readonly Vector2 LockPlace = new Vector2(0f, 81f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.48f);
        private static readonly Color Pale = new Color(0.81f, 0.84f, 0.94f);

        private RectTransform card;
        private Image picture;
        private Image plate;
        private Image padlock;
        private TMP_Text title;
        private TMP_Text line;
        private RectTransform[] sparkles;
        private string news;
        private AudioSource speaker;
        private AudioClip openSound;

        public static NextStopCard AddTo(Transform panel, TMP_Text style, string level, string news, AudioSource speaker, AudioClip openSound)
        {
            Image frame = Picture("next_card", panel, Vector2.zero);
            var show = frame.gameObject.AddComponent<NextStopCard>();
            show.card = frame.rectTransform;
            show.news = news;
            show.speaker = speaker;
            show.openSound = openSound;
            show.picture = Picture("next_locked", show.card, PicturePlace);
            show.plate = Picture("next_plate_grey", show.card, new Vector2(0f, -177f));
            show.title = Text(style, show.card, 321f, 52f, "");
            Text(style, show.card, -175f, 35f, level);
            show.line = Text(style, show.card, -258f, 33f, "");
            show.padlock = Picture("lock", show.card, LockPlace);
            show.sparkles = new RectTransform[Sparkles];
            for (int i = 0; i < Sparkles; i++)
                show.sparkles[i] = Picture("next_sparkle", show.card, PicturePlace).rectTransform;
            return show;
        }

        private static Image Picture(string file, Transform parent, Vector2 place)
        {
            var image = new GameObject(file, typeof(RectTransform)).AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(Folder + file);
            image.raycastTarget = false;
            Middle(image.rectTransform, parent, place, image.sprite.rect.size);
            return image;
        }

        private static TMP_Text Text(TMP_Text style, Transform parent, float y, float size, string words)
        {
            TMP_Text text = Instantiate(style.gameObject, parent).GetComponent<TMP_Text>();
            text.gameObject.SetActive(true);
            Middle(text.rectTransform, parent, new Vector2(0f, y), new Vector2(540f, 80f));
            text.alignment = TextAlignmentOptions.Center;
            text.fontSizeMax = size;
            text.text = words;
            return text;
        }

        private static void Middle(RectTransform part, Transform parent, Vector2 place, Vector2 size)
        {
            part.SetParent(parent, false);
            part.anchorMin = part.anchorMax = part.pivot = new Vector2(0.5f, 0.5f);
            part.sizeDelta = size;
            part.anchoredPosition = place;
        }

        // Waits outside the screen; closed for a first win, already open for every other one.
        public void Prepare(bool closed)
        {
            card.anchoredPosition = new Vector2(Outside, 0f);
            padlock.gameObject.SetActive(closed);
            padlock.sprite = Resources.Load<Sprite>(Folder + "lock");
            padlock.color = Color.white;
            padlock.rectTransform.anchoredPosition = LockPlace;
            padlock.rectTransform.localRotation = Quaternion.identity;
            foreach (RectTransform sparkle in sparkles)
                sparkle.gameObject.SetActive(false);
            Draw(!closed);
            title.text = "Next stop";
            title.color = Pale;
        }

        private void Draw(bool open)
        {
            picture.sprite = Resources.Load<Sprite>(Folder + (open ? "next_open" : "next_locked"));
            plate.sprite = Resources.Load<Sprite>(Folder + (open ? "next_plate_blue" : "next_plate_grey"));
            line.text = open ? news : "Locked";
        }

        // 0 = outside, 1 = at its place.
        public void SlideTo(float k) => card.anchoredPosition = new Vector2(Mathf.Lerp(Outside, Inside, k), 0f);

        public IEnumerator Unlock()
        {
            RectTransform part = padlock.rectTransform;
            for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                part.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 48f) * 11f);
                yield return null;
            }

            padlock.sprite = Resources.Load<Sprite>(Folder + "lock_open");
            if (speaker != null && openSound != null)
                speaker.PlayOneShot(openSound);
            Draw(true);
            title.text = "New stop!";
            title.color = Gold;
            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.9f;
                picture.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01(k * 2.2f) * Mathf.PI));
                part.anchoredPosition = LockPlace + new Vector2(90f * k, 70f * k - 420f * k * k);
                part.localRotation = Quaternion.Euler(0f, 0f, -70f * k);
                padlock.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - k) * 2.5f));
                for (int i = 0; i < sparkles.Length; i++)
                {
                    float angle = i * Mathf.PI * 2f / sparkles.Length + (i % 3) * 0.2f;
                    float far = Mathf.Lerp(120f, 200f + (i % 4) * 15f, Mathf.Sqrt(k));
                    sparkles[i].gameObject.SetActive(true);
                    sparkles[i].anchoredPosition = PicturePlace + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                    sparkles[i].localScale = Vector3.one * (Mathf.Sin(k * Mathf.PI) * (0.5f + (i % 3) * 0.25f));
                }
                yield return null;
            }
            picture.rectTransform.localScale = Vector3.one;
            padlock.gameObject.SetActive(false);
            foreach (RectTransform sparkle in sparkles)
                sparkle.gameObject.SetActive(false);
        }
    }
}
