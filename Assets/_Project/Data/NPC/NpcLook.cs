using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Data
{
    public enum NpcView { Side, Front, Back }

    // How one character looks: one picture sheet that holds all frames of the side view, then all of
    // the front view, then all of the back view. Each view has the same order: 4 breathing frames and
    // a blink, the walk, the special frames (attack, hide or alarm) and, for a hunter, the run.
    // It cuts a frame the first time somebody asks for it.
    [CreateAssetMenu(fileName = "NpcLook", menuName = "WhisperOnTheRails/NPC Look")]
    public sealed class NpcLook : ScriptableObject
    {
        private const int BreathFrames = 4;
        private const int BlinkFrame = 4;
        private const int IdleFrames = 5;
        private const float BreathTime = 2.4f; // seconds for one breath
        private const float BlinkEvery = 3.7f;
        private const float BlinkTime = 0.14f;

        [SerializeField] private Texture2D sheet;
        [SerializeField, Tooltip("The sprite this character has in the scene; one NPCData can serve several characters")]
        private Sprite portrait;
        [SerializeField] private string frameName = "npc";
        [SerializeField, Tooltip("What the special frames show: attack, hide or alarm")] private string special = "hide";

        [Header("Number of frames in every view")]
        [SerializeField, Min(1), Tooltip("The owl never walks: it sleeps in these frames")] private int walkFrames = 12;
        [SerializeField, Min(0)] private int specialFrames = 4;
        [SerializeField, Min(0), Tooltip("How many of the special frames are the bite")] private int biteFrames;
        [SerializeField, Min(0)] private int runFrames;

        [Header("Cutting the sheet")]
        [SerializeField, Min(1)] private int columns = 16;
        [SerializeField, Min(1)] private int cell = 192;
        [SerializeField, Min(1f)] private float pixelsPerUnit = 120f;
        [SerializeField] private Vector2 pivot = new Vector2(0.5f, 0.453f);

        [Header("Speed")]
        [Min(0.1f), Tooltip("Walk frames per second at 1 unit per second")] public float walkFps = 14f;
        [Min(0.1f), Tooltip("Run frames per second at 1 unit per second")] public float runFps = 6f;

        private readonly Dictionary<int, Sprite> frames = new Dictionary<int, Sprite>();

        public Sprite Portrait => portrait;
        public bool CanRun => runFrames > 0;

        // Breathes slowly and blinks every few seconds.
        public Sprite Idle(NpcView view, float time) =>
            Get(view, Mathf.Repeat(time, BlinkEvery) < BlinkTime ? BlinkFrame : Breath(time));

        public Sprite Walk(NpcView view, float frame) => Get(view, IdleFrames + (int)frame % walkFrames);

        public Sprite Run(NpcView view, float frame) =>
            Get(view, IdleFrames + walkFrames + specialFrames + (int)frame % runFrames);

        public Sprite Sleep(float time) => Get(NpcView.Front, IdleFrames + Breath(time) % walkFrames);

        // The special frames over and over: hiding, the owl's alarm, Hazel getting ready to jump.
        public Sprite Special(NpcView view, float frame) =>
            Get(view, IdleFrames + walkFrames + (int)frame % Mathf.Max(1, specialFrames - biteFrames));

        // The bite plays once and stays on its last frame.
        public Sprite Bite(NpcView view, float frame) =>
            Get(view, IdleFrames + walkFrames + specialFrames - biteFrames + Mathf.Min((int)frame, biteFrames - 1));

        private static int Breath(float time) =>
            Mathf.RoundToInt((0.5f - 0.5f * Mathf.Cos(time / BreathTime * 2f * Mathf.PI)) * (BreathFrames - 1));

        private Sprite Get(NpcView view, int number)
        {
            int index = (int)view * (IdleFrames + walkFrames + specialFrames + runFrames) + number;
            if (frames.TryGetValue(index, out Sprite sprite) && sprite != null)
                return sprite;

            // Texture coordinates start at the bottom, the frame order starts at the top.
            var area = new Rect(index % columns * cell, sheet.height - (index / columns + 1) * cell, cell, cell);
            sprite = Sprite.Create(sheet, area, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = Name(view, number);
            frames[index] = sprite;
            return sprite;
        }

        // hazel_side_3, or hazel_attack_1 (gets ready) and hazel_attack_2 (bites).
        private string Name(NpcView view, int number)
        {
            int first = IdleFrames + walkFrames;
            bool isSpecial = number >= first && number < first + specialFrames;
            return isSpecial
                ? frameName + "_" + special + (number >= first + specialFrames - biteFrames ? "_2" : "_1")
                : frameName + "_" + view.ToString().ToLowerInvariant() + "_" + (number + 1);
        }
    }
}
