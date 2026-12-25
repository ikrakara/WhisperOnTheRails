using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // All pictures of the two hedgehogs. A body sheet holds every frame (10 cells of 160 px in a row) without a hat,
    // a hat sheet holds only the hat for the same frames. Get() lays the chosen hat over the chosen body once
    // and cuts the wanted frame out. The sheets are loaded from Art/Resources/Outfits when they are needed.
    [CreateAssetMenu(menuName = "Whisper on the Rails/Player/Pip Outfit Data", fileName = "PipOutfitData")]
    public sealed class PipOutfitData : ScriptableObject
    {
        private const int Cell = 160;
        private const int Columns = 10;
        private const float PixelsPerUnit = 96f;
        private const int KeptLooks = 4; // more looks than this are thrown away again
        private const string Folder = "Outfits/";
        private const string PortraitFrame = "pip_downidle_1";
        private static readonly RectInt HatInCell = new RectInt(34, 12, 92, 64); // of the portrait, from its top left

        // Order of the frames in every sheet, left to right, top to bottom.
        // The names are pip_idle_1, pip_idle_2, ... The idle clips are 4 breathing frames and a blink.
        private static readonly (string clip, int count)[] Clips =
        {
            ("idle", 5), ("downidle", 5), ("upidle", 5), ("walk", 16), ("down", 16), ("up", 16),
            ("run", 10), ("sneak", 12), ("dash", 2), ("hit", 2), ("whisper", 2), ("hop", 6)
        };
        private static readonly string[] Frames = NameFrames();

        // The same order as the numbers in PipLook.
        private static readonly string[] Characters = { "pip", "girl" };
        private static readonly string[] Hats = { "cap", "capbow", "ribbon", "flowerhat" };
        private static readonly string[] Colours = { "blue", "pink", "red", "purple", "yellow" };
        private static readonly string[] Bags = { "brown", "green", "blue" };
        private static readonly string[] Scarves = { "red", "white", "green" };

        [NonSerialized] private readonly Dictionary<string, Sprite[]> looks = new Dictionary<string, Sprite[]>();
        [NonSerialized] private readonly List<string> order = new List<string>(); // oldest look first

        // The frame in the chosen look, or null if the frame is not one of the hedgehog's.
        public Sprite Get(string frame, bool withScarf) => Get(frame, PipLook.Character, withScarf);

        // The same for Pip (0) or Pippelle (1), for the menu that shows both.
        public Sprite Get(string frame, int character, bool withScarf) =>
            Get(frame, character, PipLook.HatOf(character), PipLook.CapOf(character), withScarf);

        // For the buttons of the menu: only the hat, in the chosen colour. It is a small texture of its own with
        // mipmaps, so it stays smooth on a small button. The caller destroys it when the colour changes.
        public Texture2D HatPicture(int hat)
        {
            Texture2D sheet = Resources.Load<Texture2D>(HatSheet(0, hat, PipLook.Cap));
            if (sheet == null)
                return null;
            int cell = Array.IndexOf(Frames, PortraitFrame);
            int left = cell % Columns * Cell + HatInCell.x;
            int bottom = sheet.height - cell / Columns * Cell - HatInCell.y - HatInCell.height;
            Color[] pixels = sheet.GetPixels(left, bottom, HatInCell.width, HatInCell.height);

            // Only the part with the hat in it, so every hat stands in the middle of its button.
            int minX = HatInCell.width, minY = HatInCell.height, maxX = 0, maxY = 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                if (pixels[i].a < 0.1f)
                    continue;
                minX = Mathf.Min(minX, i % HatInCell.width);
                maxX = Mathf.Max(maxX, i % HatInCell.width);
                minY = Mathf.Min(minY, i / HatInCell.width);
                maxY = Mathf.Max(maxY, i / HatInCell.width);
            }
            if (maxX < minX)
                return null;

            const int Side = 128; // square with a clear edge
            var picture = new Texture2D(Side, Side, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
            };
            var square = new Color[Side * Side];
            int offsetX = (Side - (maxX - minX + 1)) / 2, offsetY = (Side - (maxY - minY + 1)) / 2;
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    square[(y - minY + offsetY) * Side + x - minX + offsetX] = pixels[y * HatInCell.width + x];
            picture.SetPixels(square);
            picture.Apply(true, true);
            return picture;
        }

        private Sprite Get(string frame, int character, int hat, int colour, bool withScarf)
        {
            int index = Array.IndexOf(Frames, frame);
            if (index < 0)
                return null;

            string body = Folder + Characters[character] + "_" + Bags[PipLook.Bag] +
                (withScarf ? "_scarf_" + Scarves[PipLook.Scarf] : "");
            string top = HatSheet(character, hat, colour);
            string look = body + top;
            if (!looks.TryGetValue(look, out Sprite[] sprites) || sprites[index] == null)
            {
                Texture2D sheet = Dress(body, top);
                if (sheet == null)
                    return null;
                Forget(look);
                while (order.Count >= KeptLooks)
                    Forget(order[0]);
                sprites = Cut(sheet);
                looks[look] = sprites;
                order.Add(look);
            }
            return sprites[index];
        }

        private static string HatSheet(int character, int hat, int colour) =>
            Folder + "hat_" + Characters[character] + "_" + Hats[hat] + "_" + Colours[colour];

        // Lays the hat over the body. This happens once for a look, not every frame.
        private static Texture2D Dress(string bodyName, string hatName)
        {
            Texture2D body = Resources.Load<Texture2D>(bodyName);
            Texture2D hat = Resources.Load<Texture2D>(hatName);
            if (body == null || hat == null)
            {
                Debug.LogError("Outfit sheet is missing: " + bodyName + " or " + hatName);
                return null;
            }
            Color32[] pixels = body.GetPixels32();
            Color32[] top = hat.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
                if (top[i].a > 0)
                    pixels[i] = Over(top[i], pixels[i]);

            var sheet = new Texture2D(body.width, body.height, TextureFormat.RGBA32, false) { filterMode = body.filterMode };
            sheet.SetPixels32(pixels);
            sheet.Apply(false, true);
            Resources.UnloadAsset(body);
            return sheet;
        }

        private static Color32 Over(Color32 top, Color32 below)
        {
            if (top.a == 255 || below.a == 0)
                return top;
            float a = top.a / 255f;
            float rest = below.a / 255f * (1f - a);
            float sum = a + rest;
            return new Color32((byte)((top.r * a + below.r * rest) / sum), (byte)((top.g * a + below.g * rest) / sum),
                (byte)((top.b * a + below.b * rest) / sum), (byte)(sum * 255f));
        }

        private void Forget(string look)
        {
            order.Remove(look);
            if (!looks.TryGetValue(look, out Sprite[] sprites))
                return;
            looks.Remove(look);
            Texture2D sheet = sprites[0] != null ? sprites[0].texture : null;
            foreach (Sprite sprite in sprites)
                if (sprite != null)
                    Destroy(sprite);
            if (sheet != null)
                Destroy(sheet);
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
