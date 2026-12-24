using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // All pictures of Pip's outfits. Each sheet holds the same frames (10 cells of 160 px in a row) in
    // one colour combination. Get() cuts the wanted frame out of the sheet of the chosen look.
    [CreateAssetMenu(menuName = "Whisper on the Rails/Player/Pip Outfit Data", fileName = "PipOutfitData")]
    public sealed class PipOutfitData : ScriptableObject
    {
        private const int Cell = 160;
        private const int Columns = 10;
        private const float PixelsPerUnit = 96f;

        // Order of the frames in every sheet, left to right, top to bottom.
        // The names are pip_idle_1, pip_idle_2, ... The idle clips are 4 breathing frames and a blink.
        private static readonly (string clip, int count)[] Clips =
        {
            ("idle", 5), ("downidle", 5), ("upidle", 5), ("walk", 16), ("down", 16), ("up", 16),
            ("run", 10), ("sneak", 12), ("dash", 2), ("hit", 2), ("whisper", 2), ("hop", 6)
        };
        private static readonly string[] Frames = NameFrames();

        [Header("Order in each list: blue, pink, red cap; each with brown, then green bag")]
        [SerializeField] private Texture2D[] plainSheets;
        [SerializeField] private Texture2D[] redScarfSheets;
        [SerializeField] private Texture2D[] whiteScarfSheets;

        [NonSerialized] private readonly Dictionary<Texture2D, Sprite[]> cut = new Dictionary<Texture2D, Sprite[]>();

        // The frame in the chosen look, or null if the frame is not one of Pip's.
        public Sprite Get(string frame, bool withScarf)
        {
            int index = Array.IndexOf(Frames, frame);
            Texture2D sheet = index >= 0 ? Sheet(withScarf) : null;
            if (sheet == null)
                return null;

            if (!cut.TryGetValue(sheet, out Sprite[] sprites) || sprites[index] == null)
            {
                sprites = Cut(sheet);
                cut[sheet] = sprites;
            }
            return sprites[index];
        }

        private Texture2D Sheet(bool withScarf)
        {
            Texture2D[] sheets = !withScarf ? plainSheets : PipLook.Scarf == 0 ? redScarfSheets : whiteScarfSheets;
            int look = PipLook.Cap * PipLook.Bags + PipLook.Bag;
            return sheets != null && look < sheets.Length ? sheets[look] : null;
        }

        private static Sprite[] Cut(Texture2D sheet)
        {
            var sprites = new Sprite[Frames.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                // Texture coordinates start at the bottom, the frame order starts at the top.
                var rect = new Rect(i % Columns * Cell, sheet.height - (i / Columns + 1) * Cell, Cell, Cell);
                sprites[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit, 1, SpriteMeshType.FullRect);
                sprites[i].name = Frames[i]; // same name, so the next frame of the Animator is found again
            }
            return sprites;
        }

        private static string[] NameFrames()
        {
            var names = new List<string>();
            foreach ((string clip, int count) in Clips)
                for (int i = 1; i <= count; i++)
                    names.Add("pip_" + clip + "_" + i);
            return names.ToArray();
        }
    }
}
