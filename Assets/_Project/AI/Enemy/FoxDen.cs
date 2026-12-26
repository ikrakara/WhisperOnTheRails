using System.Collections;
using UnityEngine;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Player;

namespace WhisperOnTheRails.AI
{
    // The young fox of L1 sleeps in her burrow, nobody sees her. The first delivered letter wakes her up:
    // she comes out and runs after the player. She is slower than he is, so he can reach the bridge if he does not wait.
    public sealed class FoxDen : MonoBehaviour
    {
        [SerializeField, Tooltip("Switched off in the scene until she comes out")] private EnemyNPC fox;
        [SerializeField] private IntEventChannel onDeliveryCompleted;
        [SerializeField] private Transform player;
        [SerializeField, Tooltip("Seconds after the letter")] private float delay = 1f;
        [SerializeField, Tooltip("She knows where he is for this long; then she has to see or hear him")] private float huntTime = 8f;
        [SerializeField] private HudBanner banner;
        [SerializeField] private Sprite foxPicture;
        [SerializeField] private string warning = "A fox is coming! Run!";

        private void OnEnable() => onDeliveryCompleted.Raised += OnDelivered;
        private void OnDisable() => onDeliveryCompleted.Raised -= OnDelivered;

        private void OnDelivered(int count)
        {
            if (!fox.gameObject.activeSelf)
                StartCoroutine(ComeOut());
        }

        private IEnumerator ComeOut()
        {
            yield return new WaitForSeconds(delay);
            fox.gameObject.SetActive(true);
            banner.Show(foxPicture, warning);
            fox.Bark();
            yield return null; // her Start has to run first
            for (float t = 0f; t < huntTime; t += 1f)
            {
                fox.LookAt(player.position);
                yield return new WaitForSeconds(1f);
            }
        }
    }
}
