using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // Makes the mail train longer. The mail car with the door keeps its place, so Pip gets on and off where
    // he always did; the engine moves one car ahead and two more cars hang behind.
    // All pictures (Resources/Train) are as big as the old one-piece train, one car is CarLength long.
    public sealed class TrainCars : MonoBehaviour
    {
        private const string Folder = "Train/";
        private const string SnowEnding = "_snow";
        private const float CarLength = 358f / 96f;
        private const float EnginePart = 2f; // the lamp and the steam sit to the right of this

        // Picture and place, counted in cars from the mail car.
        private static readonly (string picture, int place)[] Others =
            { ("locomotive", 1), ("car_green", 1), ("car_red", -1), ("car_green", -2) };

        // Returns how much farther the train reaches to the right now.
        public float Couple()
        {
            var body = GetComponent<SpriteRenderer>();
            string ending = body.sprite.name.EndsWith(SnowEnding) ? SnowEnding : "";
            Sprite mailCar = Resources.Load<Sprite>(Folder + "car_mail" + ending);
            if (mailCar == null)
                return 0f;

            foreach (Transform part in transform)
                if (part.localPosition.x > EnginePart)
                    part.localPosition += Vector3.right * CarLength;
            body.sprite = mailCar;
            foreach ((string picture, int place) in Others)
                Add(Resources.Load<Sprite>(Folder + picture + ending), place, body);

            if (TryGetComponent(out BoxCollider2D wall))
            {
                wall.size += Vector2.right * CarLength * 3f;
                wall.offset += Vector2.left * CarLength * 0.5f; // one car more in front, two behind
            }
            return CarLength;
        }

        private void Add(Sprite picture, int place, SpriteRenderer body)
        {
            var car = new GameObject("Car").AddComponent<SpriteRenderer>();
            car.transform.SetParent(transform, false);
            car.transform.localPosition = Vector3.right * CarLength * place;
            car.gameObject.layer = gameObject.layer;
            car.sprite = picture;
            car.sharedMaterial = body.sharedMaterial;
            car.color = body.color;
            car.sortingLayerID = body.sortingLayerID;
        }

        // SortByY has given the mail car its place among the trees by now; the train never moves up or down.
        private void Start()
        {
            int order = GetComponent<SpriteRenderer>().sortingOrder;
            foreach (Transform part in transform)
                if (part.name == "Car")
                    part.GetComponent<SpriteRenderer>().sortingOrder = order;
        }
    }
}
