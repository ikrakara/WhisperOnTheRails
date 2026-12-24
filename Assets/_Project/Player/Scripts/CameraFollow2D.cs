using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Follows Pip smoothly, looks a little ahead of where he is going,
    // zooms out while running and can shake (the shake moves only the child camera).
    public sealed class CameraFollow2D : MonoBehaviour
    {
        private static CameraFollow2D current;

        [SerializeField] private Transform target;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float smoothTime = 0.18f;
        [SerializeField] private float lookAhead = 1.2f;
        [SerializeField] private float baseSize = 5f;
        [SerializeField] private float runSize = 6f;
        [SerializeField] private float zoomSpeed = 2f;
        [SerializeField] private bool clampToBounds = true;
        [SerializeField] private Rect bounds = new Rect(-30f, -20f, 60f, 40f);

        private PipMotor motor;
        private Vector3 velocity;
        private float shakeLeft;
        private float shakeDuration;
        private float shakeAmplitude;
        private bool focused;
        private Vector2 focusPoint;
        private float focusSize;
        private float slowUntil;

        // Shows one place instead of Pip (the opening shot of the train).
        public static void Focus(Vector2 point, float size)
        {
            if (current == null)
                return;
            current.focused = true;
            current.focusPoint = point;
            current.focusSize = size;
            current.transform.position = new Vector3(point.x, point.y, current.transform.position.z);
            current.viewCamera.orthographicSize = size;
        }

        // Glides back to Pip.
        public static void Release()
        {
            if (current == null)
                return;
            current.focused = false;
            current.slowUntil = Time.time + 1.5f;
        }

        public static void Shake(float amplitude, float duration)
        {
            if (current == null)
                return;
            current.shakeAmplitude = Mathf.Max(current.shakeLeft > 0f ? current.shakeAmplitude : 0f, amplitude);
            current.shakeDuration = duration;
            current.shakeLeft = duration;
        }

        private void OnEnable() => current = this;

        private void OnDisable()
        {
            if (current == this)
                current = null;
        }

        private void Start()
        {
            if (target == null)
                return;
            motor = target.GetComponent<PipMotor>();
            if (!focused)
                transform.position = new Vector3(target.position.x, target.position.y, transform.position.z);
        }

        private void LateUpdate()
        {
            if (target == null || viewCamera == null)
                return;

            Vector2 ahead = Vector2.zero;
            bool running = false;
            if (motor != null)
            {
                ahead = motor.Velocity * (lookAhead / motor.Data.runSpeed);
                running = motor.State == PipState.Run;
            }

            Vector3 goal = new Vector3(target.position.x + ahead.x, target.position.y + ahead.y, transform.position.z);
            if (focused)
                goal = new Vector3(focusPoint.x, focusPoint.y, transform.position.z);
            Vector3 position = Vector3.SmoothDamp(transform.position, goal, ref velocity, Time.time < slowUntil ? 0.5f : smoothTime);

            viewCamera.orthographicSize = Mathf.MoveTowards(viewCamera.orthographicSize, focused ? focusSize : running ? runSize : baseSize, zoomSpeed * Time.deltaTime);

            if (clampToBounds)
            {
                float halfH = viewCamera.orthographicSize;
                float halfW = halfH * viewCamera.aspect;
                position.x = Mathf.Clamp(position.x, bounds.xMin + halfW, Mathf.Max(bounds.xMin + halfW, bounds.xMax - halfW));
                position.y = Mathf.Clamp(position.y, bounds.yMin + halfH, Mathf.Max(bounds.yMin + halfH, bounds.yMax - halfH));
            }
            transform.position = position;

            Vector3 offset = Vector3.zero;
            if (shakeLeft > 0f)
            {
                shakeLeft -= Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(shakeLeft / shakeDuration);
                offset = (Vector3)(Random.insideUnitCircle * shakeAmplitude * k);
            }
            viewCamera.transform.localPosition = offset;
        }
    }
}
