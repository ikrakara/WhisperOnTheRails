using TMPro;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // One section of the level. When Pip first walks in, its name and a one-line tip
    // appear in the middle of the screen for a few seconds.
    [RequireComponent(typeof(Collider2D))]
    public sealed class ZoneArea : MonoBehaviour
    {
        [SerializeField] private string zoneName = "Zone";
        [SerializeField, TextArea] private string tip;
        [SerializeField] private TMP_Text banner;
        [SerializeField] private float showTime = 3.5f;

        private bool shown;
        private float hideAt;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (shown || banner == null || other.GetComponentInParent<PipMotor>() == null)
                return;
            shown = true;
            banner.text = "<size=120%>" + zoneName + "</size>\n<size=60%>" + tip + "</size>";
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
