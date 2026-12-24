using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // A round "Shh! Be quiet!" badge with Mother Owl: she lifts a wing to her beak and
    // blows softly, because her little ones are asleep.
    // It pops up once after the intro cards, when the train has arrived, and once more (smaller) the first time Pip gets LOUD.
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ShhBadge : MonoBehaviour
    {
        [SerializeField] private RectTransform badge;
        [SerializeField, Tooltip("Shows Mother Owl; the frames come from the sheet in Resources")] private Image picture;
        [SerializeField] private float showTime = 2.6f;
        [SerializeField] private float reminderScale = 0.55f;
        [SerializeField, Tooltip("The reminder shows under the noise meter, so Pip stays visible (from the top right corner)")]
        private Vector2 reminderPlace = new Vector2(-225f, -200f);

        private const string PictureName = "Cat"; // the name of the picture in L1 and L2
        private const string SheetName = "shh_owl_sheet";
        private const int Grid = 4;               // the sheet has 4 x 4 frames
        private const int RaiseFrames = 4;        // first the wing goes up, the other frames are a loop
        private const float FramesPerSecond = 11f;

        private Sprite[] frames;
        private CanvasGroup group;
        private bool reminded;
        private bool cardsRead;
        private Coroutine running;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            if (picture == null && badge != null && badge.Find(PictureName) != null)
                picture = badge.Find(PictureName).GetComponent<Image>();
            Texture2D sheet = Resources.Load<Texture2D>(SheetName);
            if (picture != null && sheet != null)
                CutFrames(sheet);
        }

        private void CutFrames(Texture2D sheet)
        {
            float size = sheet.width / (float)Grid;
            frames = new Sprite[Grid * Grid];
            for (int i = 0; i < frames.Length; i++)
            {
                // Texture coordinates start at the bottom, the frame order starts at the top.
                var area = new Rect(i % Grid * size, (Grid - 1 - i / Grid) * size, size, size);
                frames[i] = Sprite.Create(sheet, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                frames[i].name = sheet.name + "_" + (i + 1);
            }
            picture.sprite = frames[0];
        }

        private void ShowFrame(float time)
        {
            if (frames == null)
                return;
            int frame = (int)(time * FramesPerSecond);
            if (frame >= RaiseFrames)
                frame = RaiseFrames + (frame - RaiseFrames) % (frames.Length - RaiseFrames);
            picture.sprite = frames[frame];
        }

        private void OnEnable()
        {
            IntroCards.Finished += OnCardsRead;
            TrainArrivalView.Finished += OnArrived;
            EarMeter.WentLoud += OnLoud;
        }

        private void OnDisable()
        {
            IntroCards.Finished -= OnCardsRead;
            TrainArrivalView.Finished -= OnArrived;
            EarMeter.WentLoud -= OnLoud;
        }

        private void OnCardsRead() => cardsRead = true;

        private void OnArrived()
        {
            if (cardsRead)
                Play(1f, showTime);
        }

        private void OnLoud()
        {
            if (reminded || Time.timeSinceLevelLoad < 2f)
                return;
            reminded = true;
            badge.anchorMin = badge.anchorMax = Vector2.one;
            badge.anchoredPosition = reminderPlace;
            Play(reminderScale, showTime * 0.6f);
        }

        private void Play(float size, float hold)
        {
            if (running != null)
                StopCoroutine(running);
            running = StartCoroutine(Show(size, hold));
        }

        private IEnumerator Show(float size, float hold)
        {
            const float pop = 0.3f;
            ShowFrame(0f);
            for (float t = 0f; t < pop; t += Time.unscaledDeltaTime)
            {
                float k = t / pop;
                float s = k < 0.7f ? Mathf.Lerp(0.3f, 1.12f, k / 0.7f) : Mathf.Lerp(1.12f, 1f, (k - 0.7f) / 0.3f);
                badge.localScale = Vector3.one * s * size;
                group.alpha = Mathf.Clamp01(k * 2f);
                yield return null;
            }
            badge.localScale = Vector3.one * size;
            group.alpha = 1f;
            for (float t = 0f; t < hold; t += Time.unscaledDeltaTime)
            {
                badge.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 6f) * 3f);
                ShowFrame(t);
                yield return null;
            }
            for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 0.4f;
                ShowFrame(hold + t);
                yield return null;
            }
            group.alpha = 0f;
            running = null;
        }
    }
}
