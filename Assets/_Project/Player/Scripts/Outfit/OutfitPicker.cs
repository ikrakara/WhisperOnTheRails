using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // "Your Pip" in the main menu. The buttons call ChooseBoy, ChooseGirl, SetCap, SetBag and SetScarf (with the
    // number of the choice); the preview pictures and the marks on the chosen buttons follow.
    // The buttons for the hat, on the right side of the card, are copies of the first colour button.
    public sealed class OutfitPicker : MonoBehaviour
    {
        private const string PreviewFrame = "pip_idle_1";
        private const string CapLabelName = "CapLabel";
        private const float ColumnX = 366f;    // from the middle of the card
        private const float HatSize = 66f;
        private const float MarkRatio = 87f / 66f; // the mark is this much bigger than its button
        private static readonly Color Paper = new Color(0.97f, 0.87f, 0.68f);

        [SerializeField] private PipOutfitData data;
        [SerializeField, Tooltip("Pip as in level 1")] private Image preview;
        [SerializeField, Tooltip("Pip as in level 2, with the scarf (optional)")] private Image snowPreview;
        [SerializeField, Tooltip("Marks on the buttons: blue, pink, red (optional)")] private GameObject[] capMarks;
        [SerializeField, Tooltip("Marks on the buttons: brown, green (optional)")] private GameObject[] bagMarks;
        [SerializeField, Tooltip("Marks on the buttons: red, white (optional)")] private GameObject[] scarfMarks;
        [SerializeField, Tooltip("Marks on the buttons: boy, girl (optional)")] private GameObject[] characterMarks;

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
            Transform label = button.parent.Find(CapLabelName);
            if (label != null)
            {
                AddLabel(label, "Hat", ColumnX);
                label.GetComponent<TMP_Text>().text = "Colour";
            }

            for (int i = 0; i < hatMarks.Length; i++)
            {
                int choice = i;
                hatPictures[i] = AddButton(button, new Vector2(ColumnX, 172f - i * 78f), HatSize, out hatMarks[i],
                    () => PipLook.Hat = choice);
            }
        }

        private static void AddLabel(Transform original, string text, float x)
        {
            Transform label = Instantiate(original, original.parent);
            label.name = text + "Label";
            ((RectTransform)label).anchoredPosition = new Vector2(x, 232f);
            label.GetComponent<TMP_Text>().text = text;
        }

        // A copy of a colour button with a picture on it.
        private static Image AddButton(Transform original, Vector2 place, float size, out GameObject mark,
            UnityEngine.Events.UnityAction onClick)
        {
            var copy = (RectTransform)Instantiate(original, original.parent);
            copy.name = "Choice";
            copy.anchoredPosition = place;
            copy.sizeDelta = Vector2.one * size;
            copy.GetComponent<Image>().color = Paper;
            Button button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // forget the colour
            button.onClick.AddListener(onClick);
            mark = copy.GetChild(0).gameObject;
            ((RectTransform)mark.transform).sizeDelta = Vector2.one * size * MarkRatio;

            var picture = new GameObject("Picture", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            picture.transform.SetParent(copy, false);
            picture.rectTransform.sizeDelta = Vector2.one * size * 0.94f;
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            return picture;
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
