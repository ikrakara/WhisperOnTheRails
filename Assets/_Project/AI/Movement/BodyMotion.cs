using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Gives a flat picture weight. It breathes, gets flat when a paw comes down and long between two steps,
    // and it can start: first it sinks down, then it jumps up, lands flat and swings until it is calm.
    // What gets longer also gets thinner, so the body keeps its size, and the feet stay on the ground.
    // SpriteFacing says how wide the picture is while it turns.
    public sealed class BodyMotion
    {
        private const float SinkTime = 0.16f;
        private const float JumpTime = 0.3f;
        private const float SettleTime = 1.1f;
        private const float JumpHeight = 0.16f;
        private const float BreathTime = 1.5f;
        private const float Blend = 12f;

        private readonly Transform body;
        private readonly float bounce;
        private readonly float feet; // from the middle of the picture down to the feet
        private readonly Vector3 home;
        private float startAt = -10f;
        private float popAt = -10f;
        private float stretch;
        private float lean;

        public BodyMotion(Transform body, float feet, float bounce)
        {
            this.body = body;
            this.bounce = bounce;
            home = body.localPosition;
            this.feet = feet;
        }

        // It noticed something, or it is happy about its letter.
        public void Start()
        {
            if (Time.time - startAt > SinkTime + JumpTime + SettleTime)
                startAt = Time.time;
        }

        // A new pose lands with a wobble.
        public void Pop() => popAt = Time.time;

        // stepPhase: 0 to 1 is one full round of steps, below 0 it stands. leanDegrees: forward, to the right.
        public void Apply(float width, float stepPhase, bool fromTheSide, float leanDegrees, float extraStretch,
            TurnMotion turning = null)
        {
            float time = Time.time;
            float wantedStretch = extraStretch;
            float wantedLean = leanDegrees;
            if (stepPhase >= 0f)
            {
                wantedStretch += 0.034f * bounce * Mathf.Sin(stepPhase * 4f * Mathf.PI - 0.9f);
                if (!fromTheSide)
                    wantedLean += 1.7f * bounce * Mathf.Sin(stepPhase * 2f * Mathf.PI - 0.5f);
            }
            else
            {
                wantedStretch += 0.01f - 0.01f * Mathf.Cos(time / BreathTime * 2f * Mathf.PI);
                wantedLean += 0.9f * bounce * Mathf.Sin(time / BreathTime * Mathf.PI);
            }
            float k = Mathf.Clamp01(Blend * Time.deltaTime);
            stretch = Mathf.Lerp(stretch, wantedStretch, k);
            lean = Mathf.Lerp(lean, wantedLean, k);

            float tall = 1f + stretch + Startle(time - startAt, out float lift) - 0.18f * bounce * Spring(time - popAt);
            if (turning != null)
            {
                tall += turning.Stretch;
                lift += turning.Lift;
            }
            body.localScale = new Vector3(width / tall, tall, 1f);
            Quaternion turn = Quaternion.Euler(0f, 0f, -lean);
            body.localRotation = turn;
            // Everything happens around the feet, not around the middle of the picture.
            Vector3 toFeet = Vector3.down * feet;
            body.localPosition = home + toFeet - turn * (toFeet * tall) + Vector3.up * lift;
        }

        private float Startle(float t, out float lift)
        {
            lift = 0f;
            if (t < SinkTime)
                return -0.15f * bounce * Mathf.SmoothStep(0f, 1f, t / SinkTime);
            t -= SinkTime;
            if (t < JumpTime)
            {
                float u = t / JumpTime;
                lift = JumpHeight * bounce * 4f * u * (1f - u);
                return 0.15f * bounce * (u < 0.5f ? 1f - 2f * u : 0.6f * (2f * u - 1f));
            }
            return -0.15f * bounce * Spring(t - JumpTime);
        }

        // Swings around zero and gets calm.
        private static float Spring(float t) =>
            t < 0f || t > SettleTime ? 0f : Mathf.Exp(-4.2f * t) * Mathf.Cos(2.6f * 2f * Mathf.PI * t);
    }
}
