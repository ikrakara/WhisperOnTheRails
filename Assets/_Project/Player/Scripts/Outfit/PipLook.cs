using System;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // The look the player chose for Pip, kept in PlayerPrefs so it survives a restart of the game.
    // Looks only: nothing here changes how Pip plays.
    public static class PipLook
    {
        public const int Caps = 3;    // blue, pink, red
        public const int Bags = 2;    // brown, green
        public const int Scarves = 2; // red, white

        private const string CapKey = "PipCap";
        private const string BagKey = "PipBag";
        private const string ScarfKey = "PipScarf";

        public static event Action Changed;

        public static int Cap { get => Load(CapKey, Caps); set => Save(CapKey, value, Caps); }
        public static int Bag { get => Load(BagKey, Bags); set => Save(BagKey, value, Bags); }
        public static int Scarf { get => Load(ScarfKey, Scarves); set => Save(ScarfKey, value, Scarves); }

        private static int Load(string key, int count) => Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, count - 1);

        private static void Save(string key, int value, int count)
        {
            PlayerPrefs.SetInt(key, Mathf.Clamp(value, 0, count - 1));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
