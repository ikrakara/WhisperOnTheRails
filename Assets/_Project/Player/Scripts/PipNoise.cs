using System;
using System.Collections.Generic;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.Player
{
    // Turns Pip's movement into noises: every footstep, hop, landing and whisper raises a NoiseEvent.
    // Bushes, reeds, chests and doors add theirs through Emit. All of them fill the noise meter.
    // The ground under Pip (GroundSurface) makes steps louder or quieter.
    [RequireComponent(typeof(PipMotor))]
    public sealed class PipNoise : MonoBehaviour
    {
        [SerializeField] private NoiseEventChannel onNoise;
        [Tooltip("How fast the HUD loudness value falls back to zero (per second).")]
        [SerializeField] private float loudnessFall = 0.8f;

        private readonly List<GroundSurface> surfaces = new List<GroundSurface>();
        private PipMotor motor;
        private const float WhisperLoudness = 0.25f; // one bar: Hazel does not come for a whisper

        private float stepTimer;
        private bool wasMoving;

        // 0 = silent, 1 = as loud as running. For the HUD noise meter.
        public float Loudness { get; private set; }
        public GroundSurface CurrentSurface => surfaces.Count > 0 ? surfaces[surfaces.Count - 1] : null;

        // How far Pip can be heard right now (0 when standing still). The AI reads this through PipAiBridge.
        public float SteadyRadius
        {
            get
            {
                PipData data = motor.Data;
                float radius;
                switch (motor.State)
                {
                    case PipState.Sneak: radius = data.sneakNoise; break;
                    case PipState.Walk: radius = data.walkNoise; break;
                    case PipState.Run: radius = data.runNoise; break;
                    case PipState.Bump: radius = data.walkNoise; break;
                    default: return 0f;
                }
                GroundSurface surface = CurrentSurface;
                return surface != null ? radius * surface.NoiseMultiplier : radius;
            }
        }

        public event Action<PipState, GroundSurface> Stepped;
        public event Action Whispered;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
        }

        private void OnEnable()
        {
            motor.Landed += OnLanded;
            motor.Hopped += OnHopped;
        }

        private void OnDisable()
        {
            motor.Landed -= OnLanded;
            motor.Hopped -= OnHopped;
        }

        private void OnLanded()
        {
            GroundSurface surface = CurrentSurface;
            float radius = motor.Data.landingNoise * (surface != null ? surface.NoiseMultiplier : 1f);
            Emit(radius, NoiseKind.Footstep);
        }

        private void OnHopped() => Emit(motor.Data.hopNoise, NoiseKind.Footstep);

        private void Update()
        {
            PipData data = motor.Data;
            float interval = StepInterval(data);
            bool moving = interval > 0f && motor.Velocity.sqrMagnitude > 0.25f;

            if (moving)
            {
                if (!wasMoving)
                    stepTimer = interval * 0.75f; // first step comes quickly
                stepTimer += Time.deltaTime;
                if (stepTimer >= interval)
                {
                    stepTimer -= interval;
                    Step(data);
                }
            }
            wasMoving = moving;

            Loudness = Mathf.MoveTowards(Loudness, 0f, loudnessFall * Time.deltaTime);
        }

        private float StepInterval(PipData data)
        {
            switch (motor.State)
            {
                case PipState.Sneak: return data.sneakStepInterval;
                case PipState.Walk: return data.walkStepInterval;
                case PipState.Run: return data.runStepInterval;
                default: return 0f;
            }
        }

        private void Step(PipData data)
        {
            float radius = motor.State == PipState.Run ? data.runNoise
                : motor.State == PipState.Sneak ? data.sneakNoise
                : data.walkNoise;
            GroundSurface surface = CurrentSurface;
            if (surface != null)
                radius *= surface.NoiseMultiplier;

            Emit(radius, motor.State == PipState.Run ? NoiseKind.Run : NoiseKind.Footstep);
            Stepped?.Invoke(motor.State, surface);
        }

        // One whisper: the noise the recipients hear and the event the sound listens to (MailDrop, the E key).
        public void Whisper()
        {
            motor.WhisperFor(motor.Data.whisperPose);
            Emit(motor.Data.whisperNoise, NoiseKind.Whisper);
            Whispered?.Invoke();
        }

        // Public so bushes and other objects can make Pip "noisy".
        [SerializeField, Tooltip("Level-wide loudness: 1 on grass, higher on crunchy snow (L2)")]
        private float levelLoudness = 1f;

        public void Emit(float radius, NoiseKind kind)
        {
            if (kind == NoiseKind.Footstep || kind == NoiseKind.Run)
                radius *= levelLoudness;
            float loud = kind == NoiseKind.Whisper ? WhisperLoudness : Mathf.Clamp01(radius / motor.Data.runNoise);
            Loudness = Mathf.Max(Loudness, loud);
            if (onNoise != null)
                onNoise.Raise(new NoiseEvent(transform.position, radius, kind, gameObject));
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent(out GroundSurface surface) && !surfaces.Contains(surface))
                surfaces.Add(surface);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent(out GroundSurface surface))
                surfaces.Remove(surface);
        }
    }
}
