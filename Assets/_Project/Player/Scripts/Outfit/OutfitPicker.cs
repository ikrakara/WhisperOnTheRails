using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // "Your Pip" in the main menu. The buttons call SetCap, SetBag and SetScarf with the number of
    // the choice; the preview pictures and the marks on the chosen buttons follow.
    public sealed class OutfitPicker : MonoBehaviour
    {
        private const string PreviewFrame = "pip_idle_1";

        [SerializeField] private PipOutfitData data;
        [SerializeField, Tooltip("Pip as in level 1")] private Image preview;
        [SerializeField, Tooltip("Pip as in level 2, with the scarf (optional)")] private Image snowPreview;
        [SerializeField, Tooltip("Marks on the buttons: blue, pink, red (optional)")] private GameObject[] capMarks;
        [SerializeField, Tooltip("Marks on the buttons: brown, green (optional)")] private GameObject[] bagMarks;
        [SerializeField, Tooltip("Marks on the buttons: red, white (optional)")] private GameObject[] scarfMarks;

        public void SetCap(int index) => PipLook.Cap = index;
        public void SetBag(int index) => PipLook.Bag = index;
        public void SetScarf(int index) => PipLook.Scarf = index;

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
