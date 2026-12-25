using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WhisperOnTheRails.Player
{
    // Swipe left or right to choose who carries the mail. Works with the mouse, a finger, the arrow buttons,
    // the arrow keys and the gamepad. The pages follow the finger and then snap to the nearest one.
    // It is a Selectable, so keyboard and gamepad can reach it like every other button of the card.
    public sealed class PipCarousel : Selectable, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler,
        IEndDragHandler, IPointerClickHandler
    {
        [SerializeField, Tooltip("One for every character, in the order of PipLook")] private CanvasGroup[] pages;
        [SerializeField] private Image[] dots;
        [SerializeField, Tooltip("From one page to the next")] private float pageWidth = 205f;
        [SerializeField, Tooltip("Size of a page that is not chosen")] private float smallScale = 0.56f;
        [SerializeField, Tooltip("How well one sees it")] private float smallAlpha = 0.8f;
        [SerializeField, Tooltip("Seconds")] private float snapTime = 0.11f;
        [SerializeField] private Color dotOn = new Color(0.72f, 0.14f, 0.18f);
        [SerializeField] private Color dotOff = new Color(0.86f, 0.74f, 0.55f);

        private const float FlickSpeed = 500f; // a short, quick swipe is enough
        private const float Turn = 0.22f;      // or a slow one over this part of a page
        private const float PopSize = 0.10f;

        private Canvas canvas;
        private float position; // 0 = first page, 1 = second page, everything between while it moves
        private float speed;
        private float dragFrom;
        private float dragSpeed;
        private float pop; // 1 right after a choice, then it dies down
        private bool dragging;

        public int Page { get; private set; }
        public event Action<int> Picked;

        // Without an animation, for the moment the card opens.
        public void Show(int page)
        {
            Page = Mathf.Clamp(page, 0, pages.Length - 1);
            position = Page;
            speed = 0f;
            pop = 0f;
            dragging = false;
            Place();
        }

        // For the two arrow buttons: -1 or 1. After the last page comes the first one.
        public void Step(int direction) => Pick((Page + direction + pages.Length) % pages.Length);

        private void Pick(int page)
        {
            if (page == Page)
                return;
            Page = page;
            pop = 1f;
            Picked?.Invoke(page);
        }

        private void Update()
        {
            if (!Application.isPlaying) // a Selectable also runs in the editor
                return;
            if (!dragging)
                position = Mathf.SmoothDamp(position, Page, ref speed, snapTime, Mathf.Infinity, Time.unscaledDeltaTime);
            pop = Mathf.MoveTowards(pop, 0f, Time.unscaledDeltaTime * 2.6f);
            Place();
        }

        private void Place()
        {
            for (int i = 0; i < pages.Length; i++)
            {
                float away = i - position;
                float near = 1f - Mathf.Clamp01(Mathf.Abs(away));
                float size = Mathf.Lerp(smallScale, 1f, near);
                if (i == Page)
                    size *= 1f + PopSize * Mathf.Sin(pop * Mathf.PI);
                pages[i].transform.localScale = Vector3.one * size;
                ((RectTransform)pages[i].transform).anchoredPosition = new Vector2(away * pageWidth, 0f);
                pages[i].alpha = Mathf.Lerp(smallAlpha, 1f, near);
                dots[i].color = Color.Lerp(dotOff, dotOn, near);
                dots[i].transform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.15f, near);
            }
        }

        public void OnInitializePotentialDrag(PointerEventData pointer) => pointer.useDragThreshold = true;

        public void OnBeginDrag(PointerEventData pointer)
        {
            if (canvas == null)
                canvas = GetComponentInParent<Canvas>().rootCanvas;
            dragging = true;
            dragFrom = position;
            dragSpeed = 0f;
        }

        public void OnDrag(PointerEventData pointer)
        {
            float moved = (pointer.position.x - pointer.pressPosition.x) / canvas.scaleFactor;
            float wanted = dragFrom - moved / pageWidth;
            // At the ends the page follows only a little: here is nobody else.
            float inside = Mathf.Clamp(wanted, 0f, pages.Length - 1);
            position = inside + (wanted - inside) * 0.25f;
            dragSpeed = Mathf.Lerp(dragSpeed, pointer.delta.x / canvas.scaleFactor / Mathf.Max(Time.unscaledDeltaTime, 0.001f), 0.4f);
        }

        public void OnEndDrag(PointerEventData pointer)
        {
            dragging = false;
            speed = 0f;
            float moved = position - Page;
            int direction = Mathf.Abs(dragSpeed) > FlickSpeed ? -Math.Sign(dragSpeed) : Mathf.Abs(moved) > Turn ? Math.Sign(moved) : 0;
            Pick(Mathf.Clamp(Page + direction, 0, pages.Length - 1));
        }

        // A click on the small one at the side brings it to the middle.
        public void OnPointerClick(PointerEventData pointer)
        {
            if (pointer.dragging)
                return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, pointer.position,
                pointer.pressEventCamera, out Vector2 place);
            if (Mathf.Abs(place.x) > pageWidth * 0.5f)
                Pick(Mathf.Clamp(Page + Math.Sign(place.x), 0, pages.Length - 1));
        }

        // Arrow keys and gamepad: left and right turn the pages, up and down go to the other buttons.
        public override void OnMove(AxisEventData move)
        {
            if (move.moveDir == MoveDirection.Left || move.moveDir == MoveDirection.Right)
                Step(move.moveDir == MoveDirection.Left ? -1 : 1);
            else
                base.OnMove(move);
        }
    }
}
