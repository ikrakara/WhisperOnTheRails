using System;
using UnityEngine;
using WhisperOnTheRails.Core;

namespace WhisperOnTheRails.AI
{
    // Evaluates hearing, line-of-sight visibility and station stop state from TrainAnchor.
    // With an OnNoise channel assigned the NPC hears only noise events (contract-v4);
    // without one it falls back to the old TrainRuntimeState.NoiseRadius check (sandbox train).
    public sealed class NPCPerception : MonoBehaviour
    {
        [SerializeField] private TrainAnchor anchor;
        [SerializeField] private LayerMask sightMask;
        [SerializeField, Tooltip("Core/Events/OnNoise. When set, hearing uses noise events only.")]
        private NoiseEventChannel onNoise;

        private int trainLayer;

        public bool HasTrainAnchor => anchor != null;
        public bool UsesNoise => onNoise != null;
        public NoiseEventChannel NoiseChannel => onNoise; // for animals that make noise themselves

        // Raised for every noise this NPC can hear (inside the noise radius, not made by itself).
        public event Action<NoiseEvent> NoiseHeard;
        public float LastNoiseTime { get; private set; } = -100f;
        public NoiseEvent LastNoise { get; private set; }

        private void Awake()
        {
            trainLayer = LayerMask.NameToLayer("Train");
            RayEnd = transform.position;
        }

        private void OnEnable()
        {
            if (onNoise != null)
                onNoise.Raised += HandleNoise;
        }

        private void OnDisable()
        {
            if (onNoise != null)
                onNoise.Raised -= HandleNoise;
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Source == gameObject || !noise.IsHeardAt(transform.position))
                return;

            LastNoise = noise;
            LastNoiseTime = Time.time;
            NoiseHeard?.Invoke(noise);
        }

        public void UseAnchorOf(NPCPerception other) => anchor = other.anchor;

        public Vector3 RayEnd { get; private set; }
        public bool RayClear { get; private set; }

        public TrainRuntimeState Train => anchor != null ? anchor.Train : null;

        public bool CanHearTrain()
        {
            if (UsesNoise)
                return Time.time - LastNoiseTime < 0.5f;

            TrainRuntimeState train = Train;
            if (train == null)
                return false;

            float distance = Vector2.Distance(transform.position, train.Position);
            return distance <= train.NoiseRadius;
        }

        public bool CanSeeTrain(float sightRange)
        {
            TrainRuntimeState train = Train;
            if (train == null || train.IsHidden) // a bush hides him from everybody
            {
                RayEnd = transform.position;
                RayClear = false;
                return false;
            }

            Vector2 origin = transform.position;
            Vector2 target = train.Position;
            Vector2 delta = target - origin;
            RayEnd = target;

            if (delta.sqrMagnitude > sightRange * sightRange)
            {
                RayClear = false;
                return false;
            }

            RaycastHit2D hit = Physics2D.Raycast(origin, delta.normalized, delta.magnitude, sightMask);
            RayClear = hit.collider != null && hit.collider.gameObject.layer == trainLayer;
            if (hit.collider != null && !RayClear)
                RayEnd = hit.point;

            return RayClear;
        }

        public bool IsTrainStoppedAt(StationId station)
        {
            TrainRuntimeState train = Train;
            return train != null && train.IsStopped && train.CurrentStation == station;
        }
    }
}
