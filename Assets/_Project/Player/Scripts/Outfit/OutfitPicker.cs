using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // "Your Pip" in the main menu. The buttons call ChooseBoy, ChooseGirl, SetCap, SetBag and SetScarf (with the
    // number of the choice); the preview pictures and the marks on the chosen buttons follow.
    // The scene has the first colours; the other colours and
    // the buttons for the character (left side of the card) and the hat (right side) are copies of the first colour
    // button. If the scene has its own character buttons (characterMarks is filled), only the hats are added.
    public sealed class OutfitPicker : MonoBehaviour
    {
        private const string PreviewFrame = "pip_idle_1";
        private const string LevelLabelName = "Label"; // "Level 1" and "Level 2" under the two pictures

        // The card, measured from its middle: who on the left, the hats on the right, both equally far away.
        // The two pictures and the three rows of colours stand between them.
        private const float ColumnX = 342f;
        private const float TitleY = 244f;

        private const float CharacterSize = 128f; // the biggest choice, then the hat, then the colours
        private const float CharacterMark = 150f;
        private const float BoyY = 147f;
        private const float GirlY = -34f;
        private const float NameBelow = 91f;      // from the middle of the button
        private const float NameSize = 27f;
        private const string BoyName = "Pip";
        private const string GirlName = "Pippelle";
        private static readonly Color BoyColour = new Color(0.15f, 0.36f, 0.68f);
        private static readonly Color GirlColour = new Color(0.82f, 0.24f, 0.49f);

        private const float HatSize = 68f;
        private const float HatTop = 174f;
        private const float HatStep = 89f;

        private const float PictureX = 108f;
        private const float PictureY = 118f;
        private const float PictureSize = 205f;
        private const float LevelLabelY = 24f;

        private const float ColourSize = 34f;
        private const float ColourStep = 40f;
        private const float ColourY = -122f;
        private const float ColourLabelY = -78f;
        private const float ColourLabelSize = 27f;
        // The labels over the colour buttons say what gets the colour.
        private static readonly (string name, string text, float x)[] ColourLabels =
            { ("CapLabel", "Hat colour", -154f), ("BagLabel", "Bag colour", 40f), ("ScarfLabel", "Scarf colour", 194f) };

        private const float MarkRatio = 87f / 66f; // the mark is this much bigger than its button
        private static readonly Color Paper = new Color(0.97f, 0.87f, 0.68f);

        [SerializeField] private PipOutfitData data;
        [SerializeField, Tooltip("Pip as in level 1")] private Image preview;
        [SerializeField, Tooltip("Pip as in level 2, with the scarf (optional)")] private Image snowPreview;
        [SerializeField, Tooltip("Marks on the buttons: blue, pink, red (optional)")] private GameObject[] capMarks;
        [SerializeField, Tooltip("Marks on the buttons: brown, green (optional)")] private GameObject[] bagMarks;
        [SerializeField, Tooltip("Marks on the buttons: red, white (optional)")] private GameObject[] scarfMarks;
        [SerializeField, Tooltip("Marks on the buttons: boy, girl. Empty = the buttons are made here")] private GameObject[] characterMarks;

        private readonly GameObject[] hatMarks = new GameObject[PipLook.Hats];
        private readonly Image[] hatPictures = new Image[PipLook.Hats];

        public void ChooseBoy() => PipLook.Choose(0);
        public void ChooseGirl() => PipLook.Choose(1);
        public void SetCap(int index) => PipLook.Cap = index;
        public void SetBag(int index) => PipLook.Bag = index;
        public void SetScarf(int index) => PipLook.Scarf = index;

        private void Awake()
        {
            if (data == null || capMarks == null || capMarks.Length == 0 || capMarks[0] == null)
                return;
            Transform button = capMarks[0].transform.parent;
            Transform label = button.parent.Find(ColourLabels[0].name);
            if (label != null)
            {
                if (NoCharacterButtons)
                {
                    AddLabel(label, "Who", new Vector2(-ColumnX, TitleY));
                    AddLabel(label, BoyName, new Vector2(-ColumnX, BoyY - NameBelow), NameSize, BoyColour);
                    AddLabel(label, GirlName, new Vector2(-ColumnX, GirlY - NameBelow), NameSize, GirlColour);
                }
                AddLabel(label, "Hat", new Vector2(ColumnX, TitleY));
            }

            if (NoCharacterButtons)
            {
                characterMarks = new GameObject[PipLook.Characters];
                AddButton(button, new Vector2(-ColumnX, BoyY), CharacterSize, out characterMarks[0], ChooseBoy).sprite =
                    data.Portrait(0);
                AddButton(button, new Vector2(-ColumnX, GirlY), CharacterSize, out characterMarks[1], ChooseGirl).sprite =
                    data.Portrait(1);
                foreach (GameObject mark in characterMarks)
                    ((RectTransform)mark.transform).sizeDelta = Vector2.one * CharacterMark;
            }

            for (int i = 0; i < hatMarks.Length; i++)
            {
                int choice = i;
                hatPictures[i] = AddButton(button, new Vector2(ColumnX, HatTop - i * HatStep), HatSize, out hatMarks[i],
                    () => PipLook.Hat = choice);
            }

            // The colours the scene does not have, in the order of PipLook.
            capMarks = AddColours(capMarks, SetCap, new Color32(150, 102, 208, 255), new Color32(242, 194, 66, 255));
            bagMarks = AddColours(bagMarks, SetBag, new Color32(66, 110, 186, 255));
            scarfMarks = AddColours(scarfMarks, SetScarf, new Color32(66, 156, 100, 255));

            // The copies are made, now the things of the scene take their places.
            Transform card = button.parent;
            foreach ((string name, string text, float x) in ColourLabels)
                if (card.Find(name) != null)
                    SetLabel(card.Find(name), text, new Vector2(x, ColourLabelY), ColourLabelSize);
            PlaceColours(capMarks, ColourLabels[0].x);
            PlaceColours(bagMarks, ColourLabels[1].x);
            PlaceColours(scarfMarks, ColourLabels[2].x);
            PlacePicture(preview, -PictureX);
            PlacePicture(snowPreview, PictureX);
            foreach (Transform child in card)
                if (child.name == LevelLabelName)
                {
                    var level = (RectTransform)child;
                    level.anchoredPosition = new Vector2(Mathf.Sign(level.anchoredPosition.x) * PictureX, LevelLabelY);
                }
        }

        private static GameObject[] AddColours(GameObject[] marks, System.Action<int> choose, params Color32[] colours)
        {
            var all = new List<GameObject>(marks);
            foreach (Color32 colour in colours)
            {
                int choice = all.Count;
                CopyButton(marks[0].transform.parent, ColourSize, colour, out GameObject mark, () => choose(choice));
                all.Add(mark);
            }
            return all.ToArray();
        }

        private static void PlacePicture(Image picture, float x)
        {
            if (picture == null)
                return;
            picture.rectTransform.anchoredPosition = new Vector2(x, PictureY);
            picture.rectTransform.sizeDelta = Vector2.one * PictureSize;
        }

        // A row of small colour buttons around x.
        private static void PlaceColours(GameObject[] marks, float x)
        {
            for (int i = 0; marks != null && i < marks.Length; i++)
            {
                if (marks[i] == null)
                    continue;
                var button = (RectTransform)marks[i].transform.parent;
                button.sizeDelta = Vector2.one * ColourSize;
                button.anchoredPosition = new Vector2(x + (i - (marks.Length - 1) * 0.5f) * ColourStep, ColourY);
                ((RectTransform)marks[i].transform).sizeDelta = Vector2.one * ColourSize * MarkRatio;
            }
        }

        private bool NoCharacterButtons => characterMarks == null || characterMarks.Length == 0;

        private static void AddLabel(Transform original, string text, Vector2 place, float fontSize = 0f,
            Color? colour = null)
        {
            Transform label = Instantiate(original, original.parent);
            label.name = text + "Label";
            SetLabel(label, text, place, fontSize);
            if (colour.HasValue)
                label.GetComponent<TMP_Text>().color = colour.Value;
        }

        private static void SetLabel(Transform label, string text, Vector2 place, float fontSize)
        {
            ((RectTransform)label).anchoredPosition = place;
            TMP_Text words = label.GetComponent<TMP_Text>();
            words.text = text;
            if (fontSize > 0f)
                words.fontSize = fontSize;
        }

        // A copy of a colour button with a picture on it.
        private static Image AddButton(Transform original, Vector2 place, float size, out GameObject mark,
            UnityEngine.Events.UnityAction onClick)
        {
            RectTransform copy = CopyButton(original, size, Paper, out mark, onClick);
            copy.anchoredPosition = place;

            var picture = new GameObject("Picture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(copy, false);
            picture.rectTransform.sizeDelta = Vector2.one * size * 0.94f;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            return picture;
        }

        private static RectTransform CopyButton(Transform original, float size, Color colour, out GameObject mark,
            UnityEngine.Events.UnityAction onClick)
        {
            var copy = (RectTransform)Instantiate(original, original.parent);
            copy.name = "Choice";
            copy.sizeDelta = Vector2.one * size;
            copy.GetComponent<Image>().color = colour;
            Button button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // forget what the original did
            button.onClick.AddListener(onClick);
            mark = copy.GetChild(0).gameObject;
            ((RectTransform)mark.transform).sizeDelta = Vector2.one * size * MarkRatio;
            return copy;
        }

        private void OnEnable()
        {
            PipLook.Changed += Refresh;
            Refresh();
        }

        private void OnDisable() => PipLook.Changed -= Refresh;

        private void Refresh()
        {
            Show(preview, false);
            Show(snowPreview, true);
            Mark(capMarks, PipLook.Cap);
            Mark(bagMarks, PipLook.Bag);
            Mark(scarfMarks, PipLook.Scarf);
            Mark(characterMarks, PipLook.Character);
            Mark(hatMarks, PipLook.Hat);
            for (int i = 0; i < hatPictures.Length; i++)
                if (hatPictures[i] != null)
                {
                    if (hatPictures[i].sprite != null)
                        Destroy(hatPictures[i].sprite);
                    hatPictures[i].sprite = data.HatPicture(i);
                }
        }

        private void Show(Image image, bool withScarf)
        {
            if (image != null && data != null)
                image.sprite = data.Get(PreviewFrame, withScarf);
        }

        private static void Mark(GameObject[] marks, int chosen)
        {
            for (int i = 0; marks != null && i < marks.Length; i++)
                if (marks[i] != null)
                    marks[i].SetActive(i == chosen);
        }
    }
}
