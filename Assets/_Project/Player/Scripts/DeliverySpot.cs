using UnityEngine;
using UnityEngine.UI;
using WhisperOnTheRails.Delivery;

namespace WhisperOnTheRails.Player
{
    // Shows where the letter goes. A pin hops over every mailbox that waits for mail. When Pip comes into the zone the
    // camera glides closer and the rest of the picture gets a little darker. After the E key the light goes to the
    // animal that fetches its letter; then the camera glides back.
    [RequireComponent(typeof(MailDrop))]
    public sealed class DeliverySpot : MonoBehaviour
    {
        private const float PinHeight = 1.95f;
        private const float PinSize = 1.15f;

        private static readonly Color Clear = new Color(1f, 1f, 1f, 0f);

        [SerializeField] private StationZone[] stations;
        [SerializeField, Tooltip("From the station to its mailbox (the foot of the post)")] private Vector2 mailbox = new Vector2(-2.8f, 0.2f);
        [SerializeField, Tooltip("Camera size in the zone (normal: 5)")] private float zoomSize = 3.8f;
        [SerializeField, Tooltip("Seconds the camera stays with the animal after the delivery")] private float stayTime = 2.2f;
        [SerializeField, Tooltip("He walked away: the camera glides back at once")] private float leaveDistance = 4.5f;
        [SerializeField, Range(0f, 1f)] private float darkness = 0.55f;

        [Header("Pictures")]
        [SerializeField] private Sprite pinPicture;
        [SerializeField, Tooltip("Material without shading")] private Material plain;
        [SerializeField] private Image shade;

        private MailDrop mail;
        private SpriteRenderer[] pins;
        private StationZone thanks; // the station that has just got its letter
        private float thanksUntil;
        private float strength; // 0 = normal picture, 1 = everything points at the target
        private Vector2 lastTarget;

        private void Awake()
        {
            mail = GetComponent<MailDrop>();
            pins = new SpriteRenderer[stations.Length];
            for (int i = 0; i < pins.Length; i++)
            {
                pins[i] = Picture("MailPin_" + (i + 1), pinPicture);
                pins[i].transform.localScale = Vector3.one * PinSize;
            }
            shade.color = Clear;
            shade.gameObject.SetActive(true);
        }

        private SpriteRenderer Picture(string label, Sprite sprite)
        {
            var picture = new GameObject(label).AddComponent<SpriteRenderer>();
            picture.sprite = sprite;
            picture.sharedMaterial = plain;
            picture.sortingLayerName = "Overlay";
            picture.sortingOrder = 430;
            return picture;
        }

        private void LateUpdate()
        {
            StationZone zone = mail.Zone;
            if (mail.JustDelivered != null)
            {
                thanks = mail.JustDelivered;
                thanksUntil = Time.time + stayTime;
                mail.JustDelivered = null;
            }
            if (thanks != null && (Time.time > thanksUntil || Vector2.Distance(transform.position, thanks.transform.position) > leaveDistance))
                thanks = null;

            StationZone shown = thanks != null ? thanks : zone;
            bool toAnimal = thanks != null || (zone != null && mail.IsCalling);
            if (shown != null)
            {
                var animal = toAnimal ? shown.Station.Recipient as Component : null;
                Vector2 target = animal != null ? (Vector2)animal.transform.position : (Vector2)shown.transform.position + mailbox;
                lastTarget = strength < 0.05f ? target : Vector2.Lerp(lastTarget, target, 1f - Mathf.Exp(-9f * Time.deltaTime));
                CameraFollow2D.LookCloser(lastTarget, zoomSize);
            }
            else
            {
                CameraFollow2D.LookNormal();
            }

            strength = Mathf.MoveTowards(strength, shown != null ? 1f : 0f, Time.deltaTime * 3.5f);
            float soft = Mathf.SmoothStep(0f, 1f, strength);
            shade.color = new Color(1f, 1f, 1f, soft * darkness);
            if (strength > 0f && Camera.main != null)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)shade.transform.parent,
                    Camera.main.WorldToScreenPoint(lastTarget + Vector2.up * 0.9f), null, out Vector2 local);
                shade.rectTransform.anchoredPosition = local;
            }

            float hop = Mathf.Abs(Mathf.Sin(Time.time * 3f)) * 0.16f;
            for (int i = 0; i < pins.Length; i++)
            {
                // Not while the animal comes: its own speech bubble is there.
                pins[i].enabled = !stations[i].Station.IsDelivered && !(toAnimal && stations[i] == shown);
                pins[i].transform.position = (Vector2)stations[i].transform.position + mailbox + Vector2.up * (PinHeight + hop);
            }
        }
    }
}
