using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A slow wind sway for trees and bushes (rotation around the base), each with its own phase.
    public sealed class Sway : MonoBehaviour
    {
        [SerializeField] private float angle = 1.6f;
        [SerializeField] private float speed = 0.9f;

        private float phase;

        private void Awake() => phase = Random.value * 10f + transform.position.x * 0.3f;

        private void Update()
        {
            float a = Mathf.Sin(Time.time * speed + phase) * angle;
            transform.localRotation = Quaternion.Euler(0f, 0f, a);
        }
    }
}
