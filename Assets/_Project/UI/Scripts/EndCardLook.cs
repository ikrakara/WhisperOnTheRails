using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.UI
{
    // Dresses the Level Complete, Victory and Game Over panels: an enamel card with a painted scene
    // (Resources/EndCards), the title on the red plate, the message below and the buttons in one row.
    public static class EndCardLook
    {
        private const string Folder = "EndCards/end_";
        private const string SnowEnding = "_snow";
        private const float TitleY = 339f;
        private const float MessageY = -232f;
        private const float ButtonY = -313f;
        private const float ButtonGap = 24f;

        private static readonly Color Cream = new Color(1f, 0.95f, 0.83f);

        // Keeps the old look if there is no picture for this card.
        public static void Dress(GameObject panel, string picture)
        {
            Transform box = panel != null ? panel.transform.Find("Box") : null;
            Transform oldCard = box != null ? box.Find("Card") : null;
            if (oldCard == null || !oldCard.TryGetComponent(out Image old) || old.sprite == null)
                return;
            bool snow = old.sprite.name.EndsWith(SnowEnding);
            Sprite card = Resources.Load<Sprite>(Folder + picture + (snow ? SnowEnding : ""));
            if (card == null)
                return;

            var background = box.GetComponent<Image>();
            background.sprite = card;
            background.type = Image.Type.Simple;
            background.color = Color.white;
            background.enabled = true;
            ((RectTransform)box).sizeDelta = card.rect.size;
            oldCard.gameObject.SetActive(false);
            Hide(box.Find("Picture"));

            Write(box.Find("Title"), new Vector2(440f, 80f), TitleY, 56f);
            Write(box.Find("Body"), new Vector2(900f, 60f), MessageY, 36f);
            PlaceButtons(box);
        }

        private static void Hide(Transform part)
        {
            if (part != null)
                part.gameObject.SetActive(false);
        }

        private static void Write(Transform part, Vector2 size, float y, float fontSize)
        {
            if (part == null || !part.TryGetComponent(out TMP_Text text))
                return;
            Place(text.rectTransform, size, 0f, y);
            text.color = Cream;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 24f;
            text.fontSizeMax = fontSize;
        }

        private static void PlaceButtons(Transform box)
        {
            Button[] buttons = box.GetComponentsInChildren<Button>(true);
            float width = buttons.Length > 2 ? 310f : 360f;
            float x = -(buttons.Length - 1) * (width + ButtonGap) * 0.5f;
            for (int i = 0; i < buttons.Length; i++)
            {
                Place((RectTransform)buttons[i].transform, new Vector2(width, 78f), x, ButtonY);
                x += width + ButtonGap;

                Navigation way = buttons[i].navigation; // left and right, like they stand now
                way.mode = Navigation.Mode.Explicit;
                way.selectOnLeft = way.selectOnUp = buttons[(i + buttons.Length - 1) % buttons.Length];
                way.selectOnRight = way.selectOnDown = buttons[(i + 1) % buttons.Length];
                buttons[i].navigation = way;
            }
        }

        private static void Place(RectTransform part, Vector2 size, float x, float y)
        {
            part.anchorMin = part.anchorMax = part.pivot = new Vector2(0.5f, 0.5f);
            part.sizeDelta = size;
            part.anchoredPosition = new Vector2(x, y);
        }
    }
}
