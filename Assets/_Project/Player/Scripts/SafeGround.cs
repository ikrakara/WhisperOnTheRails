using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Marks a trigger area (stepping stone, bridge end, raft, ice floe) where Pip can stand above water.
    [RequireComponent(typeof(Collider2D))]
    public sealed class SafeGround : MonoBehaviour
    {
        // Every step in the level, so PipWater can find the nearest one when Pip lands.
        public static readonly List<SafeGround> All = new List<SafeGround>();

        public Collider2D Area { get; private set; }

        private void Awake() => Area = GetComponent<Collider2D>();
        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);
    }
}
