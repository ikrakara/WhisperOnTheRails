using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // The pictures of the giraffe. All of them are in one sheet; this cuts it and says which one to show.
    public sealed class GiraffeLook
    {
        public enum Clip { Graze, Walk, HeadDown, Aim, Spit, Laugh }

        private const int Columns = 8;
        private const int Rows = 6;
        private const float PixelsPerUnit = 120f;
        private static readonly Vector2 Feet = new Vector2(0.5f, 0.0278f);

        // First frame, number of frames, frames per second and loop, in the order of Clip.
        private static readonly (int first, int count, float fps, bool loop)[] Clips =
        {
            (0, 16, 8f, true), (16, 12, 12f, true), (28, 6, 20f, false),
            (34, 2, 8f, true), (36, 3, 12f, false), (39, 8, 12f, true)
        };

        private readonly Texture2D sheet;
        private readonly Sprite[] frames = new Sprite[Columns * Rows];

        public GiraffeLook(Texture2D sheet) => this.sheet = sheet;

        public static float Length(Clip clip) => Clips[(int)clip].count / Clips[(int)clip].fps;

        // backwards: the head goes up again with the pictures of the head going down.
        public Sprite Get(Clip clip, float time, bool backwards = false)
        {
            (int first, int count, float fps, bool loop) = Clips[(int)clip];
            int frame = (int)(time * fps);
            frame = loop ? frame % count : Mathf.Min(frame, count - 1);
            return Cut(first + (backwards ? count - 1 - frame : frame));
        }

        private Sprite Cut(int index)
        {
            if (frames[index] != null)
                return frames[index];
            float width = sheet.width / (float)Columns;
            float height = sheet.height / (float)Rows;
            // Texture coordinates start at the bottom, the frame order starts at the top.
            var area = new Rect(index % Columns * width, (Rows - 1 - index / Columns) * height, width, height);
            frames[index] = Sprite.Create(sheet, area, Feet, PixelsPerUnit, 0, SpriteMeshType.FullRect);
            return frames[index];
        }
    }
}
