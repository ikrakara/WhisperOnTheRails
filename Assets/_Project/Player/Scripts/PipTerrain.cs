using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Tracks the ice and snow areas Pip stands in. PipMotor reads Grip (how fast he can
    // change speed: low on ice, so he slides) and SpeedMultiplier (deep snow slows him).
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipTerrain : MonoBehaviour
    {
        [SerializeField, Range(0.02f, 1f)] private float iceGrip = 0.12f;

        private PipMotor motor;
        private int iceCount;
        private readonly System.Collections.Generic.List<SlowZone> slow = new System.Collections.Generic.List<SlowZone>();

        public bool OnIce => iceCount > 0 && !motor.IsAirborne;
        public float Grip => OnIce ? iceGrip : 1f;
        public float SpeedMultiplier
        {
            get
            {
                float m = 1f;
                foreach (SlowZone z in slow)
                    if (z != null)
                        m = Mathf.Min(m, z.SpeedMultiplier);
                return motor.IsAirborne ? 1f : m;
            }
        }

        private void Awake() => motor = GetComponent<PipMotor>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<IceZone>() != null) iceCount++;
            if (other.TryGetComponent(out SlowZone z) && !slow.Contains(z)) slow.Add(z);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<IceZone>() != null) iceCount = Mathf.Max(0, iceCount - 1);
            if (other.TryGetComponent(out SlowZone z)) slow.Remove(z);
        }
    }
}
