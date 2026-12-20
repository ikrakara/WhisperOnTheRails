using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Hello check for Sema's first PR: proves that a script, its .meta file and a prefab reach the other machine intact.
    public class HelloAiCheck : MonoBehaviour
    {
        [SerializeField] private string message = "HelloAiCheck: AI folder is alive";

        private void Start()
        {
            Debug.Log(message, this);
        }
    }
}