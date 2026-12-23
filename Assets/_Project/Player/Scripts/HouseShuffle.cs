using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace WhisperOnTheRails.Player
{
    // L2 is different every time: the three houses with mail and the three empty ones swap places
    // when the level starts, so the player has to look for lit windows instead of learning the map.
    // A recipient moves together with the house, the hiding bush and the points he walks to.
    // Runs before everything else, so the A* grid and the NPCs only ever see the new places.
    [DefaultExecutionOrder(-200)]
    public sealed class HouseShuffle : MonoBehaviour
    {
        // A place in the level where any house can stand.
        [Serializable]
        private struct Plot
        {
            public Transform house;
            public Transform wait;
            public Transform approach;
            public Transform hide;
        }

        // A house with mail and everything that belongs to its recipient.
        [Serializable]
        private struct Home
        {
            public Transform station;
            public Transform recipient;
            public Transform wait;
            public Transform approach;
            public Transform hide;
            public Transform bush;
        }

        private static readonly Vector3 BushOffset = new Vector3(-0.2f, 0.45f, 0f);
        private static int lastLit = -1; // the plots with mail last time, one bit each

        [SerializeField] private Plot[] plots;
        [SerializeField] private Home[] homes;
        [SerializeField] private EmptyHouse[] emptyHouses;

        private void Awake()
        {
            List<int> order;
            int lit;
            do
            {
                order = Shuffled(plots.Length);
                lit = 0;
                for (int i = 0; i < homes.Length; i++)
                    lit |= 1 << order[i];
            }
            while (lit == lastLit); // never the same houses twice in a row
            lastLit = lit;

            for (int i = 0; i < homes.Length; i++)
                Place(homes[i], plots[order[i]]);
            for (int i = 0; i < emptyHouses.Length; i++)
                emptyHouses[i].MoveTo(plots[order[homes.Length + i]].house.position);
        }

        private static void Place(Home home, Plot plot)
        {
            home.station.position = plot.house.position;
            home.recipient.position = plot.wait.position;
            home.wait.position = plot.wait.position;
            home.approach.position = plot.approach.position;
            home.hide.position = plot.hide.position;
            home.bush.position = plot.hide.position + BushOffset;
        }

        private static List<int> Shuffled(int count)
        {
            var list = new List<int>();
            for (int i = 0; i < count; i++)
                list.Insert(Random.Range(0, i + 1), i);
            return list;
        }
    }
}
