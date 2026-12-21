using System;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Pip's acorn pouch: throws an acorn the way Pip is facing and collects acorns he walks over.
    [RequireComponent(typeof(PipMotor))]
    public sealed class AcornThrower : MonoBehaviour
    {
        [SerializeField] private Acorn acornPrefab;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip throwClip;
        [SerializeField] private AudioClip pickupClip;
        [SerializeField, Tooltip("Small ring shown where the next acorn will land")] private Transform aimMarker;

        private PipMotor motor;
        private PipInput input;

        public int Count { get; private set; }
        public event Action<int> CountChanged;

        private void Awake()
        {
            motor = GetComponent<PipMotor>();
            input = GetComponent<PipInput>();
        }

        private void Start()
        {
            Count = motor.Data.startAcorns;
            CountChanged?.Invoke(Count);
        }

        private void Update()
        {
            Vector2 origin = transform.position;
            Vector2 aim = input.AimPoint(origin, motor.Data.throwDistance) ?? origin + motor.Facing * motor.Data.throwDistance;
            if (aimMarker != null)
            {
                bool show = Count > 0 && (aim - origin).sqrMagnitude >= 1f;
                aimMarker.gameObject.SetActive(show);
                if (show)
                    aimMarker.position = aim;
            }

            if (!input.ThrowPressed || Count <= 0 || motor.IsStunned || acornPrefab == null)
                return;

            PipData data = motor.Data;
            Vector2 target = aim;
            if ((target - origin).sqrMagnitude < 1f)
                target = origin + motor.Facing * data.throwDistance;
            Vector2 start = origin + (target - origin).normalized * 0.4f;
            Acorn acorn = Instantiate(acornPrefab, start, Quaternion.identity);
            acorn.Launch(target, data.throwFlightTime, data.acornNoise, gameObject);
            Count--;
            CountChanged?.Invoke(Count);
            Play(throwClip);
        }

        public void AddAcorns(int amount)
        {
            Count += amount;
            CountChanged?.Invoke(Count);
            Play(pickupClip);
        }

        private void Play(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }
    }
}
