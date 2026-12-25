using System;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // The look the player chose, kept in PlayerPrefs so it survives a restart of the game.
    // Looks only: nothing here changes how the hedgehog plays. Pip and Pippelle each keep their own hat.
    public static class PipLook
    {
        public const int Characters = 2; // Pip, the girl
        public const int Hats = 4;       // post cap, post cap with a bow, ribbon, flower hat
        public const int Caps = 5;       // colour of the hat: blue, pink, red, purple, yellow
        public const int Bags = 3;       // brown, green, blue
        public const int Scarves = 3;    // red, white, green

        private const int Ribbon = 2;
        private const int Pink = 1;

        private const string CharacterKey = "PipCharacter";
        private static readonly string[] HatKeys = { "PipHat", "PippelleHat" };
        private static readonly string[] CapKeys = { "PipCap", "PippelleCap" };
        private const string BagKey = "PipBag";
        private const string ScarfKey = "PipScarf";

        public static event Action Changed;

        public static int Character { get => Load(CharacterKey, Characters); set => Save(CharacterKey, value, Characters); }
        public static int Hat { get => HatOf(Character); set => Save(HatKeys[Character], value, Hats); }
        public static int Cap { get => CapOf(Character); set => Save(CapKeys[Character], value, Caps); }
        public static int Bag { get => Load(BagKey, Bags); set => Save(BagKey, value, Bags); }
        public static int Scarf { get => Load(ScarfKey, Scarves); set => Save(ScarfKey, value, Scarves); }

        // Nobody has chosen yet: Pip starts with the blue post cap, Pippelle with the pink ribbon.
        public static int HatOf(int character) => Load(HatKeys[character], Hats, character == 1 ? Ribbon : 0);
        public static int CapOf(int character) => Load(CapKeys[character], Caps, character == 1 ? Pink : 0);

        private static int Load(string key, int count, int start = 0) =>
            Mathf.Clamp(PlayerPrefs.GetInt(key, start), 0, count - 1);

        private static void Save(string key, int value, int count)
        {
            PlayerPrefs.SetInt(key, Mathf.Clamp(value, 0, count - 1));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
