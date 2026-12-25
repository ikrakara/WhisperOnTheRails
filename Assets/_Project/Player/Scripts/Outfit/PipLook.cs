using System;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // The look the player chose, kept in PlayerPrefs so it survives a restart of the game.
    // Looks only: nothing here changes how the hedgehog plays.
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
        private const string HatKey = "PipHat";
        private const string CapKey = "PipCap";
        private const string BagKey = "PipBag";
        private const string ScarfKey = "PipScarf";

        public static event Action Changed;

        public static int Character { get => Load(CharacterKey, Characters); set => Save(CharacterKey, value, Characters); }
        public static int Hat { get => Load(HatKey, Hats); set => Save(HatKey, value, Hats); }
        public static int Cap { get => Load(CapKey, Caps); set => Save(CapKey, value, Caps); }
        public static int Bag { get => Load(BagKey, Bags); set => Save(BagKey, value, Bags); }
        public static int Scarf { get => Load(ScarfKey, Scarves); set => Save(ScarfKey, value, Scarves); }

        // A new character starts in the clothes that suit her or him best; the player can change them afterwards.
        public static void Choose(int character)
        {
            if (character == Character)
                return;
            bool girl = character == 1;
            PlayerPrefs.SetInt(HatKey, girl ? Ribbon : 0);
            PlayerPrefs.SetInt(CapKey, girl ? Pink : 0);
            Character = character;
        }

        private static int Load(string key, int count) => Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, count - 1);

        private static void Save(string key, int value, int count)
        {
            PlayerPrefs.SetInt(key, Mathf.Clamp(value, 0, count - 1));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
