using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Decides at the start of the level which of the boxes below it are empty. The number is fixed and only the
    // places change, so a run is never all luck or no luck.
    public sealed class BoxLuck : MonoBehaviour
    {
        [SerializeField, Min(0)] private int emptyBoxes = 2;

        private void Awake()
        {
            var boxes = new List<TreasureBox>(GetComponentsInChildren<TreasureBox>());
            for (int i = 0; i < emptyBoxes && boxes.Count > 0; i++)
            {
                int pick = Random.Range(0, boxes.Count);
                boxes[pick].IsEmpty = true;
                boxes.RemoveAt(pick);
            }
        }
    }
}
