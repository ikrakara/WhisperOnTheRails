using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using WhisperOnTheRails.Core;
using WhisperOnTheRails.Delivery;

namespace WhisperOnTheRails.Player
{
    // M opens a big map of the level: Pip, the houses that wait for a letter, the delivered ones, the ticket and the
    // train. The game stands still meanwhile and Pip hears no keys. M or Esc closes it.
    // In L2 every house looks the same until its letter is there: the player has to look for lit windows.
    // The picture is taken once, by a copy of the minimap camera, so the enemies stay secret here too.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class BigMap : MonoBehaviour
    {
        private const float FadeTime = 0.14f;

        [Header("Level")]
        [SerializeField] private GameStateManager game;
        [SerializeField] private LevelTimer timer;
        [SerializeField] private PipInput pip;
        [SerializeField] private StationZone[] stations;
        [SerializeField, Tooltip("Who lives there, same order as the stations")] private string[] names;
        [SerializeField, Tooltip("L2: houses without mail")] private EmptyHouse[] emptyHouses;
        [SerializeField, Tooltip("L2 only")] private TrainTicket ticket;
        [SerializeField, Tooltip("Where the ticket is")] private Transform ticketPlace;
        [SerializeField] private Transform trainDoor;

        [Header("Picture")]
        [SerializeField] private Camera minimapCamera;
        [SerializeField, Tooltip("Layer of the small icons; the big map has its own")] private LayerMask smallIcons;
        [SerializeField, Tooltip("The part of the world on the map")] private Rect world = new Rect(-30f, -20f, 60f, 40f);

        [Header("Screen")]
        [SerializeField] private RectTransform card;
        [SerializeField] private RawImage view;
        [SerializeField, Tooltip("Copied for every place; its first child is the name plate")] private Image spot;
        [SerializeField] private Image ring;
        [SerializeField] private RectTransform pipPin;
        [SerializeField, Tooltip("Shows Pip in his own clothes")] private Image pipFace;
        [SerializeField] private SpriteRenderer pipBody;
        [SerializeField] private Image[] letters;
        [SerializeField] private TMP_Text time;
        [SerializeField] private TMP_Text task;

        [Header("Icons")]
        [SerializeField] private Sprite waitingIcon;
        [SerializeField] private Sprite doneIcon;
        [SerializeField] private Sprite ticketIcon;
        [SerializeField] private Sprite trainIcon;
        [SerializeField] private Sprite letterDone;
        [SerializeField] private Sprite letterOpen;

        private CanvasGroup group;
        private Image[] stationSpots;
        private Image ticketSpot;
        private Camera photographer;
        private RenderTexture picture;
        private bool open;
        private bool busy;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            card.gameObject.SetActive(false);
        }

        private void Start()
        {
            // After HouseShuffle, so every icon stands on the right house.
            foreach (EmptyHouse house in emptyHouses)
                AddSpot(waitingIcon, house.transform.position + Vector3.up * 1.2f, null);
            stationSpots = new Image[stations.Length];
            for (int i = 0; i < stations.Length; i++)
                stationSpots[i] = AddSpot(waitingIcon, stations[i].transform.position + Vector3.up * 0.6f, names[i]);
            AddSpot(trainIcon, trainDoor.position + Vector3.up * 0.4f, "Train");
            if (ticket != null)
                ticketSpot = AddSpot(ticketIcon, ticketPlace.position, "Train ticket");
            spot.gameObject.SetActive(false);
            ring.gameObject.SetActive(false);
            pipPin.SetAsLastSibling();
        }

        private void OnDestroy()
        {
            if (picture != null)
                picture.Release();
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool map = (keys != null && keys.mKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);
            bool back = (keys != null && keys.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);

            if (!busy && !open && map && game.State == GameState.Playing && Time.timeScale > 0f && !pip.GetComponent<PipMotor>().Locked)
                StartCoroutine(Open());
            else if (!busy && open && (map || back))
                StartCoroutine(Close());

            if (open)
            {
                float beat = Time.unscaledTime * 1.1f;
                ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.7f, Mathf.Repeat(beat, 1f));
                Color color = ring.color;
                color.a = 1f - Mathf.Repeat(beat, 1f);
                ring.color = color;
                pipPin.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f));
            }
        }

        private IEnumerator Open()
        {
            busy = true;
            Time.timeScale = 0f;
            pip.enabled = false; // no hop, throw or step gets through
            game.PauseLocked = true;
            yield return TakePicture();
            Fill();
            card.gameObject.SetActive(true);
            open = true;
            yield return Fade(0f, 1f);
            busy = false;
        }

        private IEnumerator Close()
        {
            busy = true;
            yield return Fade(1f, 0f);
            open = false;
            card.gameObject.SetActive(false);
            Time.timeScale = 1f;
            pip.enabled = true;
            yield return null; // the Esc that closed the map must not open the pause menu
            game.PauseLocked = false;
            busy = false;
        }

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(from, to, t / FadeTime);
                group.alpha = k;
                card.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, k);
                yield return null;
            }
            group.alpha = to;
            card.localScale = Vector3.one;
        }

        private IEnumerator TakePicture()
        {
            if (photographer == null)
            {
                Rect size = view.rectTransform.rect;
                picture = new RenderTexture(Mathf.RoundToInt(size.width), Mathf.RoundToInt(size.height), 24) { name = "BigMap" };
                photographer = Instantiate(minimapCamera, minimapCamera.transform.parent);
                photographer.name = "BigMapCamera";
                photographer.targetTexture = picture;
                photographer.cullingMask &= ~smallIcons.value;
                photographer.orthographicSize = world.height * 0.5f;
                photographer.transform.position = new Vector3(world.center.x, world.center.y, minimapCamera.transform.position.z);
                view.texture = picture;
            }
            photographer.enabled = true;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            photographer.enabled = false; // one picture is enough: it costs nothing while the player reads
        }

        private void Fill()
        {
            int done = 0;
            for (int i = 0; i < stations.Length; i++)
            {
                bool delivered = stations[i].Station.IsDelivered;
                stationSpots[i].sprite = delivered ? doneIcon : waitingIcon;
                stationSpots[i].transform.GetChild(0).gameObject.SetActive(delivered || emptyHouses.Length == 0);
                if (delivered)
                    done++;
            }
            for (int i = 0; i < letters.Length; i++)
                letters[i].sprite = i < done ? letterDone : letterOpen;

            bool ticketOpen = ticket != null && game.AllDelivered && !ticket.IsTaken;
            if (ticketSpot != null)
                ticketSpot.gameObject.SetActive(ticketOpen);
            ring.gameObject.SetActive(ticketOpen);
            if (ticketOpen)
                ring.rectTransform.anchoredPosition = ticketSpot.rectTransform.anchoredPosition;

            pipFace.sprite = pipBody.sprite;
            pipFace.rectTransform.localScale = new Vector3(pipBody.flipX ? -1f : 1f, 1f, 1f);
            pipPin.anchoredPosition = OnMap(pip.transform.position);
            time.text = LevelProgress.Clock(timer.WholeSecondsLeft);
            int left = stations.Length - done;
            task.text = left > 0 ? $"Bring {left} more {(left == 1 ? "letter" : "letters")}\nto the lit houses."
                : ticketOpen ? "Take the ticket\nfrom the snowman\non the lake."
                : "Go back\nto the train!";
        }

        private Image AddSpot(Sprite icon, Vector3 place, string label)
        {
            Image copy = Instantiate(spot, spot.transform.parent);
            copy.name = "Spot_" + (label ?? "Empty");
            copy.sprite = icon;
            copy.SetNativeSize();
            copy.rectTransform.anchoredPosition = OnMap(place);
            var plate = (RectTransform)copy.transform.GetChild(0);
            plate.gameObject.SetActive(label != null);
            if (label != null)
            {
                var text = plate.GetComponentInChildren<TMP_Text>();
                text.text = label;
                plate.sizeDelta = new Vector2(text.GetPreferredValues(label).x + 44f, plate.sizeDelta.y);
                float room = (view.rectTransform.rect.width - plate.sizeDelta.x) * 0.5f - 6f; // the name stays on the map
                float middle = copy.rectTransform.anchoredPosition.x;
                plate.anchoredPosition = new Vector2(Mathf.Clamp(middle, -room, room) - middle, -copy.rectTransform.sizeDelta.y * 0.5f - 18f);
            }
            return copy;
        }

        // From the world to the map; the icons are anchored in the middle of the picture.
        private Vector2 OnMap(Vector3 place)
        {
            Vector2 size = view.rectTransform.rect.size;
            return new Vector2((place.x - world.center.x) / world.width * size.x, (place.y - world.center.y) / world.height * size.y);
        }
    }
}
