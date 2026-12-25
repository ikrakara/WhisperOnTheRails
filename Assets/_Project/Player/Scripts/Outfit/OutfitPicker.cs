using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // "Your Pip" in the main menu: the carousel chooses who it is, the level switch shows the stage of that level
    // (the scarf and its choice belong to the snow), and the buttons below call SetHat, SetCap, SetBag and SetScarf with the number
    // of the choice. PipLook keeps the choice, so L1 and L2 show the same hedgehog.
    public sealed class OutfitPicker : MonoBehaviour
    {
        // The idle animation of the game: four frames of breathing, now and then a blink (frame 5).
        private static readonly int[] Breathing = { 1, 2, 3, 4, 1, 2, 3, 4, 5, 2, 3, 4 };
        private const float FramesPerSecond = 6f;

        [SerializeField] private PipOutfitData data;

        [Header("Who")]
        [SerializeField] private PipCarousel carousel;
        [SerializeField, Tooltip("One for every character")] private Image[] looks;
        [SerializeField, Tooltip("One for every character")] private string[] names = { "Pip", "Pippelle" };
        [SerializeField, Tooltip("One for every character")] private Sprite[] plates;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private Image namePlate;

        [Header("Level 1 or level 2")]
        [SerializeField] private Image stage;
        [SerializeField] private Sprite[] stages;
        [SerializeField, Tooltip("Slides under the chosen level")] private RectTransform knob;
        [SerializeField] private TMP_Text[] levelLabels;
        [SerializeField] private Color labelOn = new Color(1f, 0.95f, 0.82f);
        [SerializeField] private Color labelOff = new Color(0.36f, 0.22f, 0.15f);

        [Header("Marks on the chosen buttons")]
        [SerializeField] private GameObject[] hatMarks;
        [SerializeField] private GameObject[] capMarks;
        [SerializeField] private GameObject[] bagMarks;
        [SerializeField] private GameObject[] scarfMarks;
        [SerializeField, Tooltip("The hats on the buttons, they have the chosen colour")] private RawImage[] hatPictures;

        [Header("The scarf is only worn in level 2")]
        [SerializeField, Tooltip("All the choices")] private RectTransform choices;
        [SerializeField] private GameObject scarfChoice;
        [SerializeField, Tooltip("To the right while the scarf is away, so the others stay in the middle")] private float choicesMove = 82f;

        private int level;
        private int shownFrame;

        public void SetHat(int index) => PipLook.Hat = index;
        public void SetCap(int index) => PipLook.Cap = index;
        public void SetBag(int index) => PipLook.Bag = index;
        public void SetScarf(int index) => PipLook.Scarf = index;

        // 0 = level 1, 1 = level 2. It only changes what the card shows; the game always starts with level 1.
        public void ShowLevel(int index)
        {
            level = index;
            stage.sprite = stages[index];
            for (int i = 0; i < levelLabels.Length; i++)
                levelLabels[i].color = i == index ? labelOn : labelOff;
            scarfChoice.SetActive(index == 1);
            choices.anchoredPosition = new Vector2(index == 1 ? 0f : choicesMove, 0f);
            ShowLooks();
        }

        private void OnEnable()
        {
            carousel.Picked += Choose;
            PipLook.Changed += Refresh;
            carousel.Show(PipLook.Character);
            ShowLevel(0);
            MoveKnob(1f);
            Refresh();
        }

        private void OnDisable()
        {
            carousel.Picked -= Choose;
            PipLook.Changed -= Refresh;
        }

        private void Update()
        {
            MoveKnob(1f - Mathf.Exp(-16f * Time.unscaledDeltaTime));
            int frame = Breathing[(int)(Time.unscaledTime * FramesPerSecond) % Breathing.Length];
            if (frame == shownFrame)
                return;
            shownFrame = frame;
            ShowLooks();
        }

        private void MoveKnob(float part)
        {
            float x = Mathf.Lerp(knob.anchoredPosition.x, levelLabels[level].rectTransform.anchoredPosition.x, part);
            knob.anchoredPosition = new Vector2(x, knob.anchoredPosition.y);
        }

        private static void Choose(int character) => PipLook.Character = character;

        private void Refresh()
        {
            ShowLooks();
            nameLabel.text = names[PipLook.Character];
            namePlate.sprite = plates[PipLook.Character];
            Mark(hatMarks, PipLook.Hat);
            Mark(capMarks, PipLook.Cap);
            Mark(bagMarks, PipLook.Bag);
            Mark(scarfMarks, PipLook.Scarf);
            for (int i = 0; i < hatPictures.Length; i++)
            {
                if (hatPictures[i].texture != null)
                    Destroy(hatPictures[i].texture);
                hatPictures[i].texture = data.HatPicture(i);
            }
        }

        private void ShowLooks()
        {
            string frame = "pip_idle_" + Mathf.Max(1, shownFrame);
            for (int i = 0; i < looks.Length; i++)
                looks[i].sprite = data.Get(frame, i, level == 1);
        }

        private static void Mark(GameObject[] marks, int chosen)
        {
            for (int i = 0; i < marks.Length; i++)
                marks[i].SetActive(i == chosen);
        }
    }
}
