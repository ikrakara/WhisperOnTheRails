using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // All pictures of Pip's outfits. Each sheet holds the same 27 frames (7 x 4 cells of 48 px) in one
    // colour combination. Get() cuts the wanted frame out of the sheet of the chosen look.
    [CreateAssetMenu(menuName = "Whisper on the Rails/Player/Pip Outfit Data", fileName = "PipOutfitData")]
    public sealed class PipOutfitData : ScriptableObject
    {
        private const int Cell = 48;
        private const int Columns = 7;
        private const int Rows = 4;
        private const float PixelsPerUnit = 32f;

        // Order of the frames in every sheet, left to right, top to bottom.
        private static readonly string[] Frames =
        {
            "pip_idle_1", "pip_idle_2", "pip_walk_1", "pip_walk_2", "pip_walk_3", "pip_walk_4", "pip_run_1",
            "pip_run_2", "pip_run_3", "pip_run_4", "pip_sneak_1", "pip_sneak_2", "pip_dash_1", "pip_dash_2",
            "pip_hit_1", "pip_hit_2", "pip_whisper_1", "pip_whisper_2", "pip_hop_1", "pip_hop_2", "pip_hop_3",
            "pip_down_1", "pip_down_2", "pip_down_3", "pip_up_1", "pip_up_2", "pip_up_3"
        };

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
                var rect = new Rect(i % Columns * Cell, (Rows - 1 - i / Columns) * Cell, Cell, Cell);
                sprites[i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.5f), PixelsPerUnit, 1, SpriteMeshType.FullRect);
                sprites[i].name = Frames[i]; // same name, so the next frame of the Animator is found again
            }
            return sprites;
        }
    }
}
