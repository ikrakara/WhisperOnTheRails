using TMPro;
using UnityEngine;
using WhisperOnTheRails.Delivery;

namespace WhisperOnTheRails.Player
{
    // Tells the player where to go: the objective line at the top and an arrow that points to the
    // next station in story order (village, stream, grove), then to the train.
    public sealed class ObjectiveGuide : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private StationZone[] stations;
        [SerializeField, Tooltip("Train door: the goal after the last delivery")] private Transform train;
        [SerializeField] private RectTransform arrow;
        [SerializeField] private TMP_Text objectiveText;
        [SerializeField] private float edgePadding = 70f;
        [SerializeField, Tooltip("Off when the minimap shows the way")] private bool showArrow;
        [SerializeField, Tooltip("Who lives at each station, same order as stations")] private string[] recipientNames;

        private const int Train = -1;
        private int shownTarget = -2; // station index the text shows now; nothing yet

        private void LateUpdate()
        {
            if (player == null || stations == null)
                return;

            Transform target = null;
            int index = Train;
            for (int i = 0; i < stations.Length; i++)
            {
                StationZone zone = stations[i];
                if (zone == null || zone.Station == null || zone.Station.IsDelivered)
                    continue;
                target = zone.transform;
                index = i;
                break;
            }

            if (index == Train)
                target = train;
            if (index != shownTarget)
            {
                shownTarget = index;
                ShowObjective(index);
            }

            UpdateArrow(target);
        }

        // Called only when the goal changes, not every frame.
        private void ShowObjective(int index)
        {
            if (objectiveText == null)
                return;
            string goal = "Back to the train!";
            if (index != Train)
                goal = recipientNames != null && index < recipientNames.Length ? recipientNames[index] : "the next mailbox";
            objectiveText.text = "<color=#FFD36B>NEXT:</color>  " + goal;
        }

        private void UpdateArrow(Transform target)
        {
            Camera cam = Camera.main;
            if (arrow == null || cam == null || target == null || !showArrow)
            {
                if (arrow != null)
                    arrow.gameObject.SetActive(false);
                return;
            }

            Vector3 vp = cam.WorldToViewportPoint(target.position);
            bool onScreen = vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.08f && vp.y < 0.92f;
            arrow.gameObject.SetActive(true);
            if (onScreen)
            {
                // Target visible: the arrow bobs above it and points down.
                var area = (RectTransform)arrow.parent;
                Vector2 screen = cam.WorldToScreenPoint(target.position + Vector3.up * 2.2f);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out Vector2 local);
                arrow.anchoredPosition = local + Vector2.up * (Mathf.Sin(Time.unscaledTime * 5f) * 12f);
                arrow.localRotation = Quaternion.Euler(0f, 0f, -90f);
                arrow.localScale = Vector3.one;
                return;
            }

            var canvas = (RectTransform)arrow.parent;
            Vector2 half = canvas.rect.size * 0.5f - new Vector2(edgePadding, edgePadding);
            Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (dir.sqrMagnitude < 0.0001f)
                dir = Vector2.up;
            dir.Normalize();
            float scale = Mathf.Min(half.x / Mathf.Max(0.001f, Mathf.Abs(dir.x)), half.y / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            arrow.anchoredPosition = dir * scale;
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 6f) * 0.08f;
            arrow.localScale = new Vector3(pulse, pulse, 1f);
        }
    }
}
