using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // A fog patch that drifts slowly sideways and wraps around inside the map.
    public sealed class FogDrift : MonoBehaviour
    {
        [SerializeField] private float speed = 0.25f;
        [SerializeField] private float minX = -34f;
        [SerializeField] private float maxX = 34f;

        private void Update()
        {
            Vector3 p = transform.position;
            p.x += speed * Time.deltaTime;
            if (p.x > maxX)
                p.x = minX;
            transform.position = p;
        }
    }
}
