using System.Collections;
using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Small moves of Pip that the player does not steer: getting off the train and boarding it again.
    public static class PipScene
    {
        private const float HopHeight = 0.35f;
        private const float StepTime = 0.17f;

        public static IEnumerator Run(Transform pip, PipAnimator look, PipFootsteps steps, Vector3 to, float speed)
        {
            float nextStep = 0f;
            while ((to - pip.position).sqrMagnitude > 0.0004f)
            {
                Vector3 way = to - pip.position;
                float now = Mathf.Clamp(way.magnitude * 6f, 1.6f, speed); // slows down before he stops
                if (look != null)
                    look.Perform(way.normalized * now);
                pip.position = Vector3.MoveTowards(pip.position, to, now * Time.deltaTime);
                if (steps != null && Time.time >= nextStep)
                {
                    steps.PlayStep();
                    nextStep = Time.time + StepTime * speed / now;
                }
                yield return null;
            }
        }

        public static IEnumerator Hop(Transform pip, PipAnimator look, Vector3 from, Vector3 to, float time)
        {
            if (look != null)
                look.Perform((to - from) / time);
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                pip.position = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * HopHeight);
                yield return null;
            }
            pip.position = to;
            if (look != null)
                look.Duck(); // lands flat
        }
    }
}
