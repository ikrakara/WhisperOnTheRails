using TMPro;
using UnityEngine;
using WhisperOnTheRails.Train;

namespace WhisperOnTheRails.Player
{
    // The line on the Game Over card: no hearts left or no time left.
    [RequireComponent(typeof(TMP_Text))]
    public sealed class GameOverReason : MonoBehaviour
    {
        [SerializeField] private TrainDurability hearts;
        [SerializeField] private string noHearts = "Pip is too tired to go on.";
        [SerializeField] private string noTime = "The mail did not arrive in time.";

        // The card is switched on when the game is over, so this runs at the right moment.
        private void OnEnable()
        {
            GetComponent<TMP_Text>().text = hearts != null && hearts.Current <= 0 ? noHearts : noTime;
        }
    }
}
