using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // One more lost penguin starts here (the first two come with the place of the giraffe, see GiraffeTrap).
    public sealed class ExtraPenguin : MonoBehaviour
    {
        private const string PrefabName = "Penguin";

        private void Awake()
        {
            var penguin = Resources.Load<GameObject>(PrefabName);
            if (penguin != null)
                Instantiate(penguin, transform.position, Quaternion.identity);
        }
    }
}
