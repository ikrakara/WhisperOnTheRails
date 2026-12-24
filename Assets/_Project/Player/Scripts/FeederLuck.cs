using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Decides at the start of the level which of the winter feeders below it has food; the others are closed.
    // The burning lantern shows it from far away, like the lit windows of the houses.
    public sealed class FeederLuck : MonoBehaviour
    {
        [SerializeField, Min(0)] private int openFeeders = 1;

        private void Awake()
        {
            var feeders = GetComponentsInChildren<BerryBush>();
            int open = openFeeders;
            for (int i = 0; i < feeders.Length; i++)
            {
                // Every feeder has the same chance: places left to open / feeders left.
                if (Random.Range(0, feeders.Length - i) < open)
                    open--;
                else
                    feeders[i].Close();
            }
        }
    }
}
