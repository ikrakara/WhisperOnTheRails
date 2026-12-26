using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // The end of a level, about two seconds long: the round window opens, the card comes up, the "DELIVERED" stamp
    // hits it, hearts and time are counted, and the next level comes in from the right (NextStopCard).
    // The buttons wake up last, so no key press gets lost or hits too early.
    // Runs on unscaled time because the game is frozen behind the card. Pictures: Resources/EndCards.
    public sealed class LevelEndShow : MonoBehaviour
    {
        private const string Folder = "EndCards/";
        private const float RowY = -227f;
        private const float SmallCard = 0.92f; // it makes room for the next stop
        private const float CardLeft = -320f;
        private const float EndingY = -464f;
        private const float EndingHeight = 150f;

        private RectTransform box;
        private RectTransform stamp;
        private RectTransform record; // "New record!"
        private Button[] buttons;
        private TMP_Text hearts;
        private TMP_Text time;
        private CanvasGroup row;
        private NextStopCard nextStop; // null after the last level
        private CanvasGroup ending;    // only after the last level: how the story ends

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
            record = Picture("record", box, new Vector2(-392f, 222f), 92f);
            record.localRotation = Quaternion.Euler(0f, 0f, 7f);
            foreach (Button button in buttons)
                button.gameObject.AddComponent<CanvasGroup>();
        }

        public void AddNextStop(string level, string news, AudioSource speaker, AudioClip openSound) =>
            nextStop = NextStopCard.AddTo(transform, hearts, level, news, speaker, openSound);

        public void AddEnding(string words)
        {
            RectTransform plate = Picture("ending", box, new Vector2(0f, EndingY), EndingHeight);
            ending = plate.gameObject.AddComponent<CanvasGroup>();
            var text = Instantiate(hearts.gameObject, plate).GetComponent<TMP_Text>();
            Middle(text.rectTransform, plate, new Vector2(0f, 2f), new Vector2(860f, 70f));
            text.alignment = TextAlignmentOptions.Center;
            text.fontSizeMax = 42f;
            text.text = words;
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

        public IEnumerator Play(int heartsLeft, int secondsLeft, bool firstWin, bool newRecord)
        {
            record.gameObject.SetActive(false);
            box.localScale = Vector3.one;
            if (nextStop != null)
                nextStop.Prepare(firstWin);
            foreach (Button button in buttons)
            {
                button.interactable = false;
                button.GetComponent<CanvasGroup>().alpha = 0f;
            }
            stamp.gameObject.SetActive(false);
            row.alpha = 0f;
            if (ending != null)
                ending.alpha = 0f;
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
            if (newRecord)
                yield return ShowRecord();
            if (nextStop != null)
                yield return ShowNextStop(firstWin);

            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                if (ending != null)
                    ending.alpha = t / 0.2f;
                foreach (Button button in buttons)
                    button.GetComponent<CanvasGroup>().alpha = t / 0.2f;
                yield return null;
            }
            if (ending != null)
                ending.alpha = 1f;
            foreach (Button button in buttons)
            {
                button.GetComponent<CanvasGroup>().alpha = 1f;
                button.interactable = true;
            }
        }

        // Pops up from nothing, a little too big, and settles.
        private IEnumerator ShowRecord()
        {
            record.gameObject.SetActive(true);
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.35f;
                record.localScale = Vector3.one * (k < 0.65f ? Mathf.Lerp(0f, 1.25f, k / 0.65f) : Mathf.Lerp(1.25f, 1f, (k - 0.65f) / 0.35f));
                yield return null;
            }
            record.localScale = Vector3.one;
        }

        private IEnumerator ShowNextStop(bool firstWin)
        {
            yield return Wait(0.25f);
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                MakeRoom(Mathf.SmoothStep(0f, 1f, t / 0.4f));
                yield return null;
            }
            MakeRoom(1f);
            if (firstWin)
                yield return nextStop.Unlock();
        }

        private void MakeRoom(float k)
        {
            box.anchoredPosition = new Vector2(CardLeft * k, 0f);
            box.localScale = Vector3.one * Mathf.Lerp(1f, SmallCard, k);
            nextStop.SlideTo(k);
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
