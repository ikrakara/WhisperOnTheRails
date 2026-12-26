using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.UI
{
    // The rail line under the title of the main menu: one round stop per level. A finished level has a tick, a closed
    // one a padlock, and the little train is on its way to the next one. A new level is one more entry in the list:
    // the line gets longer, and from four levels on the stops get smaller.
    public sealed class LevelLine : MonoBehaviour
    {
        [Serializable]
        private struct Level
        {
            [Tooltip("Scene of the level")] public string scene;
            [Tooltip("This scene must be finished first; empty = always open")] public string needs;
            public Sprite open;
            public Sprite locked;
        }

        private const float LongLine = 780f; // width for four levels and more, up to the Play sign
        private const float RailEnd = 140f;  // rail that goes on past the first and the last stop

        [SerializeField] private Level[] levels;
        [SerializeField, Tooltip("Parts: Tick, Lock, Plate/Name")] private RectTransform stop;
        [SerializeField] private RectTransform rail;
        [SerializeField] private RectTransform shade;
        [SerializeField] private RectTransform train;
        [SerializeField] private Sprite donePlate;
        [SerializeField] private Sprite openPlate;
        [SerializeField] private Sprite lockedPlate;

        private RectTransform[] stops;

        private void Awake()
        {
            int count = levels.Length;
            float gap = count <= 2 ? 280f : count == 3 ? 250f : LongLine / count;
            float middle = count <= 2 ? 0f : count == 3 ? -60f : -80f;
            float length = (count - 1) * gap + 2f * RailEnd;
            rail.anchoredPosition = new Vector2(middle, 0f);
            rail.sizeDelta = new Vector2(length, rail.sizeDelta.y);
            shade.anchoredPosition = new Vector2(middle, shade.anchoredPosition.y);
            shade.sizeDelta = new Vector2(length + 160f, shade.sizeDelta.y);

            stops = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                stops[i] = i == 0 ? stop : Instantiate(stop, stop.parent);
                stops[i].anchoredPosition = new Vector2(middle + (i - (count - 1) * 0.5f) * gap, 0f);
                stops[i].localScale = Vector3.one * (count <= 3 ? 1f : 0.84f);
                stops[i].Find("Plate/Name").GetComponent<TMP_Text>().text = "Level " + (i + 1);
            }
            train.SetAsLastSibling();
        }

        private void OnEnable()
        {
            LevelProgress.Cleared += Draw;
            Draw();
        }

        private void OnDisable() => LevelProgress.Cleared -= Draw;

        private void Draw()
        {
            int next = 0; // the newest open level
            for (int i = 0; i < levels.Length; i++)
            {
                bool open = string.IsNullOrEmpty(levels[i].needs) || LevelProgress.IsDone(levels[i].needs);
                bool done = LevelProgress.IsDone(levels[i].scene);
                stops[i].GetComponent<Image>().sprite = open ? levels[i].open : levels[i].locked;
                stops[i].Find("Tick").gameObject.SetActive(done);
                stops[i].Find("Lock").gameObject.SetActive(!open);
                stops[i].Find("Plate").GetComponent<Image>().sprite = done ? donePlate : open ? openPlate : lockedPlate;
                if (open)
                    next = i;
            }
            bool space = levels.Length <= 3;
            train.gameObject.SetActive(space && next > 0);
            if (next > 0)
                train.anchoredPosition = new Vector2(
                    (stops[next - 1].anchoredPosition.x + stops[next].anchoredPosition.x) * 0.5f, train.anchoredPosition.y);
        }
    }
}
