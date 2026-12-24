using UnityEngine;

namespace WhisperOnTheRails.Player
{
    // The signal lamp in Pip's paw: a small arm holds it in front of him, it swings when he walks
    // and it is drawn together with him, so trees and houses cover both of them.
    [DefaultExecutionOrder(20)] // after PipAnimator, PipOutfit and SortByY
    public sealed class HeldLamp : MonoBehaviour
    {
        private const string ArmName = "pip_arm";
        private const float LampSize = 0.485f;
        private const float RingBelowPaw = 0.134f; // from the paw down to the middle of the lamp

        // Where the paw is, in the units of his body picture (its middle is 0, 0).
        private static readonly Vector2 SidePaw = new Vector2(0.61f, -0.21f);
        private static readonly Vector2 FrontPaw = new Vector2(0.46f, -0.19f);
        private static readonly Vector2 BackPaw = new Vector2(-0.63f, -0.19f);

        private SpriteRenderer lamp;
        private SpriteRenderer body;
        private SpriteRenderer arm;
        private PipMotor pip;
        private PipAnimator look;
        private float swing;

        public void Hold(SpriteRenderer lampPicture, PipMotor owner)
        {
            lamp = lampPicture;
            pip = owner;
            look = pip.GetComponent<PipAnimator>();
            body = look.Body;
            arm = new GameObject("Arm").AddComponent<SpriteRenderer>();
            arm.transform.SetParent(body.transform, false); // it turns, hops and breathes with him
            arm.sprite = Resources.Load<Sprite>(ArmName);
            arm.sharedMaterial = body.sharedMaterial;
            arm.gameObject.layer = body.gameObject.layer;
        }

        private void OnDisable()
        {
            if (arm != null)
                Destroy(arm.gameObject);
        }

        private void LateUpdate()
        {
            if (arm == null)
                return;
            bool away = look.FacesAway;
            bool left = away || (!look.FacesCamera && body.flipX);
            Vector2 paw = away ? BackPaw : look.FacesCamera ? FrontPaw : SidePaw;
            if (left && !away)
                paw.x = -paw.x;
            arm.flipX = left;
            arm.transform.localPosition = paw;
            arm.transform.localRotation = Quaternion.Euler(0f, 0f, left ? -12f : 12f);

            // The lamp hangs: it stays behind when he walks and swings a little.
            swing = Mathf.Lerp(swing, -5f * pip.Velocity.x, 6f * Time.deltaTime);
            Quaternion turn = Quaternion.Euler(0f, 0f, swing + 4f * Mathf.Sin(Time.time * 3f));
            lamp.transform.SetPositionAndRotation(arm.transform.position + turn * Vector3.down * RingBelowPaw, turn);
            lamp.transform.localScale = new Vector3(LampSize * Mathf.Min(1f, Mathf.Abs(look.Turn)), LampSize, 1f);

            Draw(lamp, away ? -2 : 1);
            Draw(arm, away ? -1 : 2);
        }

        private void Draw(SpriteRenderer part, int order)
        {
            part.sortingLayerID = body.sortingLayerID;
            part.sortingOrder = body.sortingOrder + order;
            part.color = new Color(1f, 1f, 1f, body.color.a); // he can hide with it
        }
    }
}
