using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // How a turn from one view to another looks, for the animals and for Pip. The picture gets narrow, changes and
    // gets wide again. Light characters make a tiny hop meanwhile and land flat; heavy ones sink down and swing up.
    // It says how wide, tall and high the picture is; it never moves the character itself.
    public sealed class TurnMotion
    {
        private const float TurnTime = 0.32f;
        private const float Narrow = 0.42f;
        private const float HopHeight = 0.12f;
        private const float HopStretch = 0.1f;
        private const float HopLanding = 0.13f;
        private const float SoftSink = 0.11f;
        private const float SoftSwing = 0.1f;
        private const float SettleTime = 0.6f;

        private float open = 1f; // 1 = shows its full width, 0 = as narrow as it gets
        private float landedAt = -10f;
        private bool changed;
        private float strength = 1f;
        private bool hops;

        public float Width { get; private set; } = 1f;
        public float Stretch { get; private set; } // added to the height
        public float Lift { get; private set; }    // units above the ground
        public bool JustLanded { get; private set; } // true for one frame at the end of a hop

        // wantsTurn: another view is wanted than the one shown. Returns true when it is time to change the picture.
        public bool Tick(bool wantsTurn, bool mayHop, float bounce)
        {
            JustLanded = false;
            if (open >= 1f && wantsTurn)
            {
                hops = mayHop;
                strength = bounce;
            }
            open = Mathf.MoveTowards(open, wantsTurn ? 0f : 1f, 2f / TurnTime * Time.deltaTime);
            bool change = wantsTurn && open <= 0f;
            changed |= change;
            if (changed && open >= 1f)
            {
                changed = false;
                landedAt = Time.time;
                JustLanded = hops;
            }

            Width = Mathf.Lerp(Narrow, 1f, Mathf.SmoothStep(0f, 1f, open));
            float middle = Mathf.Sin((1f - open) * 0.5f * Mathf.PI); // 0 at both ends of the turn, 1 half way
            float t = Time.time - landedAt;
            float after = t < SettleTime ? Mathf.Exp(-9f * t) : 0f;
            Lift = hops ? HopHeight * strength * middle * middle : 0f;
            Stretch = strength * (hops
                ? HopStretch * middle - HopLanding * after * Mathf.Cos(20f * t)
                : -SoftSink * middle + SoftSwing * after * Mathf.Sin(20f * t));
            return change;
        }
    }
}
