using TMPro;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // When Hazel steals a letter: a big message, a bouncing "Your letter is here!" sign over her burrow
    // and a pulsing red dot on the minimap. All hidden again once every letter is back.
    public sealed class BurrowBeacon : MonoBehaviour
    {
        [SerializeField] private LetterBag bag;
        [SerializeField] private SpriteRenderer sign;
        [SerializeField] private SpriteRenderer mapDot;
        [SerializeField] private TMP_Text banner;
        [SerializeField] private float bannerTime = 3.5f;

        private int lastStolen;
        private float hideBannerAt;
        private Vector3 signBase;

        private void Awake()
        {
            if (sign != null)
                signBase = sign.transform.localPosition;
        }

        private void OnEnable()
        {
            if (bag != null)
                bag.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            if (bag != null)
                bag.Changed -= Refresh;
        }

        private void Refresh()
        {
            int stolen = bag != null ? bag.Stolen : 0;
            if (stolen > lastStolen && banner != null)
            {
                banner.text = "<size=120%>Hazel stole a letter!</size>\n<size=60%>Get it back at her burrow: the red dot on the map</size>";
                banner.transform.parent.gameObject.SetActive(true);
                hideBannerAt = Time.time + bannerTime;
            }
            lastStolen = stolen;
            if (sign != null)
                sign.enabled = stolen > 0;
            if (mapDot != null)
                mapDot.enabled = stolen > 0;
        }

        private void Update()
        {
            if (hideBannerAt > 0f && Time.time >= hideBannerAt)
            {
                hideBannerAt = 0f;
                if (banner != null)
                    banner.transform.parent.gameObject.SetActive(false);
            }
            if (sign != null && sign.enabled)
                sign.transform.localPosition = signBase + Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.3f;
            if (mapDot != null && mapDot.enabled)
                mapDot.transform.localScale = Vector3.one * (6f + Mathf.Sin(Time.time * 6f));
        }
    }
}
