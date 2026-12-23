using TMPro;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // One section of the level. When Pip first walks in, its name
    // appears for a moment. The layout, lanterns and map show the way, not text.
    [RequireComponent(typeof(Collider2D))]
    public sealed class ZoneArea : MonoBehaviour
    {
        [SerializeField] private string zoneName = "Zone";
        [SerializeField] private TMP_Text banner;
        [SerializeField] private float showTime = 2f;

        private bool shown;
        private float hideAt;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown || banner == null || other.GetComponentInParent<PipMotor>() == null)
                return;
            shown = true;
            banner.text = zoneName;
            banner.transform.parent.gameObject.SetActive(true);
            hideAt = Time.time + showTime;
        }

        private void Update()
        {
            if (hideAt > 0f && Time.time >= hideAt)
            {
                hideAt = 0f;
                if (banner != null)
                    banner.transform.parent.gameObject.SetActive(false);
            }
        }
    }
}
