using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // The end of a level, about two seconds long: the round window opens, the card comes up, the "DELIVERED" stamp
    // hits it, hearts and time are counted. The buttons wake up last, so no key press gets lost or hits too early.
    // Runs on unscaled time because the game is frozen behind the card. Pictures: Resources/EndCards.
    public sealed class LevelEndShow : MonoBehaviour
    {
        private const string Folder = "EndCards/";
        private const float RowY = -227f;

        private RectTransform box;
        private RectTransform stamp;
        private Button[] buttons;
        private TMP_Text hearts;
        private TMP_Text time;
        private CanvasGroup row;

        // Prepares the card; EndCardLook has dressed it before.
        public static LevelEndShow AddTo(GameObject panel)
        {
            Transform box = panel != null ? panel.transform.Find("Box") : null;
            var show = panel != null ? panel.AddComponent<LevelEndShow>() : null;
            if (box != null)
                show.Build((RectTransform)box);
            return show;
        }

        private void Build(RectTransform card)
        {
            box = card;
            buttons = box.GetComponentsInChildren<Button>(true);
            Transform message = box.Find("Body");

            row = new GameObject("Result", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
            Middle((RectTransform)row.transform, box, Vector2.zero, box.sizeDelta);
            hearts = Counter("heart", message, -150f);
            time = Counter("clock", message, 150f);
            message.gameObject.SetActive(false); // the letters on the card say it already

            stamp = Picture("stamp", box, new Vector2(385f, 210f), 250f);
            foreach (Button button in buttons)
                button.gameObject.AddComponent<CanvasGroup>();
        }

        private TMP_Text Counter(string icon, Transform message, float x)
        {
            Picture(icon, row.transform, new Vector2(x - 80f, RowY), 46f);
            var text = Instantiate(message.gameObject, row.transform).GetComponent<TMP_Text>();
            Middle(text.rectTransform, row.transform, new Vector2(x + 50f, RowY), new Vector2(200f, 56f));
            text.alignment = TextAlignmentOptions.Left;
            text.fontSizeMax = 36f;
            return text;
        }

        private static RectTransform Picture(string file, Transform parent, Vector2 place, float height)
        {
            var image = new GameObject(file, typeof(RectTransform)).AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(Folder + file);
            image.raycastTarget = false;
            Rect size = image.sprite.rect;
            Middle(image.rectTransform, parent, place, new Vector2(size.width * height / size.height, height));
            return image.rectTransform;
        }

        private static void Middle(RectTransform part, Transform parent, Vector2 place, Vector2 size)
        {
            part.SetParent(parent, false);
            part.anchorMin = part.anchorMax = part.pivot = new Vector2(0.5f, 0.5f);
            part.sizeDelta = size;
            part.anchoredPosition = place;
        }

        public IEnumerator Play(int heartsLeft, int secondsLeft)
        {
            foreach (Button button in buttons)
            {
                button.interactable = false;
                button.GetComponent<CanvasGroup>().alpha = 0f;
            }
            stamp.gameObject.SetActive(false);
            row.alpha = 0f;
            hearts.text = "";
            time.text = "";

            StartCoroutine(IrisWipe.Open(0.55f));
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.5f;
                float back = 1f + 2.4f * Mathf.Pow(k - 1f, 3f) + 1.4f * Mathf.Pow(k - 1f, 2f); // a little too far and back
                box.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-900f, 0f, back));
                yield return null;
            }
            box.anchoredPosition = Vector2.zero;

            yield return Wait(0.12f);
            yield return Stamp();

            row.alpha = 1f;
            for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.6f);
                Write(Mathf.RoundToInt(heartsLeft * k), Mathf.RoundToInt(secondsLeft * k));
                yield return null;
            }
            Write(heartsLeft, secondsLeft);

            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                foreach (Button button in buttons)
                    button.GetComponent<CanvasGroup>().alpha = t / 0.2f;
                yield return null;
            }
            foreach (Button button in buttons)
            {
                button.GetComponent<CanvasGroup>().alpha = 1f;
                button.interactable = true;
            }
        }

        // Big and see-through, then it hits the card, and the card shakes a little.
        private IEnumerator Stamp()
        {
            var ink = stamp.GetComponent<Image>();
            stamp.gameObject.SetActive(true);
            for (float t = 0f; t < 0.16f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.16f;
                stamp.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, k * k);
                ink.color = new Color(1f, 1f, 1f, k);
                yield return null;
            }
            stamp.localScale = Vector3.one;
            ink.color = Color.white;
            for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime)
            {
                float k = 1f - t / 0.22f;
                box.anchoredPosition = Random.insideUnitCircle * (9f * k);
                stamp.localScale = Vector3.one * (1f - 0.06f * k);
                yield return null;
            }
            box.anchoredPosition = Vector2.zero;
            stamp.localScale = Vector3.one;
        }

        private void Write(int heartsLeft, int secondsLeft)
        {
            hearts.text = heartsLeft + (heartsLeft == 1 ? " heart" : " hearts");
            time.text = LevelProgress.Clock(secondsLeft) + " left";
        }

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
                yield return null;
        }
    }
}
