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

        private const float HalfPip = 0.2f; // his collider is a little wider than this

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
            if (Train != null && Train.IsUnnoticed)
                return; // he has just fallen into a pit: nothing leads to him now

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

            RaycastHit2D hit = Look(origin, target);
            RayClear = IsPlayer(hit);
            if (hit.collider != null && !RayClear)
                RayEnd = hit.point;

            // Half of him behind a trunk is still seen, or he would flicker in and out of sight.
            Vector2 side = new Vector2(-delta.y, delta.x).normalized * HalfPip;
            if (!RayClear && (IsPlayer(Look(origin, target + side)) || IsPlayer(Look(origin, target - side))))
            {
                RayClear = true;
                RayEnd = target;
            }
            return RayClear;
        }

        // Triggers (water, ice, bushes) do not block the view: Queries Hit Triggers is off in this project.
        private RaycastHit2D Look(Vector2 from, Vector2 to) => Physics2D.Linecast(from, to, sightMask);
        private bool IsPlayer(RaycastHit2D hit) => hit.collider != null && hit.collider.gameObject.layer == trainLayer;

        public bool IsTrainStoppedAt(StationId station)
        {
            TrainRuntimeState train = Train;
            return train != null && train.IsStopped && train.CurrentStation == station;
        }
    }
}
