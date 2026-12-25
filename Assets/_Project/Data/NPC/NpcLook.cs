using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Data
{
    public enum NpcView { Side, Front, Back }

    // How one character looks: one picture sheet that holds all frames of the side view, then all of
    // the front view, then all of the back view. Each view has the same order: standing, the same with
    // closed eyes, the walk, the special frames (attack, hide, alarm or lamp) and, for a hunter, the run.
    // It cuts a frame the first time somebody asks for it. Breathing and bouncing is done by BodyMotion.
    [CreateAssetMenu(fileName = "NpcLook", menuName = "WhisperOnTheRails/NPC Look")]
    public sealed class NpcLook : ScriptableObject
    {
        private const float IdleTime = 3f; // seconds for one round of the standing frames
        private const float BlinkEvery = 3.7f;
        private const float BlinkTime = 0.14f;
        private const float GroundRow = 29f; // the feet stand this many pixels above the edge of a cell

        [SerializeField] private Texture2D sheet;
        [SerializeField, Tooltip("The sprite this character has in the scene; one NPCData can serve several characters")]
        private Sprite portrait;
        [SerializeField] private string frameName = "npc";
        [SerializeField, Tooltip("What the special frames show: attack, hide, alarm or lamp")] private string special = "hide";

        [Header("Number of frames in every view")]
        [SerializeField, Min(1)] private int idleFrames = 1;
        [SerializeField, Min(1), Tooltip("The owl never walks: it sleeps in these frames")] private int walkFrames = 16;
        [SerializeField, Min(0)] private int specialFrames = 4;
        [SerializeField, Min(0), Tooltip("Special frames that are shown only once at the start, for example lifting the lamp")] private int introFrames;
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
        [SerializeField, Min(0.1f)] private float specialFps = 9f;

        [Header("Weight")]
        [SerializeField, Range(0f, 1.5f), Tooltip("Light animals bounce a lot, heavy ones only a little")] private float bounce = 1f;
        [SerializeField, Tooltip("Light animals make a tiny hop when they turn, heavy ones turn softly")] private bool hopsWhenTurning;

        private readonly Dictionary<int, Sprite> frames = new Dictionary<int, Sprite>();

        public Sprite Portrait => portrait;
        public bool CanRun => runFrames > 0;
        public int WalkFrames => walkFrames;
        public int RunFrames => runFrames;
        public float SpecialFps => specialFps;
        public float Bounce => bounce;
        public bool HopsWhenTurning => hopsWhenTurning;

        // From the pivot down to the feet, in units.
        public float FeetBelow => (pivot.y * cell - GroundRow) / pixelsPerUnit;

        private int FirstWalk => idleFrames * 2;
        private int FirstSpecial => FirstWalk + walkFrames;
        private int FirstRun => FirstSpecial + specialFrames;

        // Stands, moves its tail or lamp a little and blinks every few seconds.
        public Sprite Idle(NpcView view, float time)
        {
            int frame = (int)(Mathf.Repeat(time / IdleTime, 1f) * idleFrames);
            return Get(view, Mathf.Repeat(time, BlinkEvery) < BlinkTime ? idleFrames + frame : frame);
        }

        public Sprite Walk(NpcView view, float frame) => Get(view, FirstWalk + (int)frame % walkFrames);

        public Sprite Run(NpcView view, float frame) => Get(view, FirstRun + (int)frame % runFrames);

        public Sprite Sleep() => Get(NpcView.Front, FirstWalk);

        // First the intro once, then the other special frames over and over; without others the last one stays.
        public Sprite Special(NpcView view, float frame)
        {
            int loop = specialFrames - biteFrames - introFrames;
            int number = (int)frame;
            if (number >= introFrames)
                number = loop > 0 ? introFrames + (number - introFrames) % loop : introFrames - 1;
            return Get(view, FirstSpecial + number);
        }

        // The bite plays once and stays on its last frame.
        public Sprite Bite(NpcView view, float frame) =>
            Get(view, FirstRun - biteFrames + Mathf.Min((int)frame, biteFrames - 1));

        private Sprite Get(NpcView view, int number)
        {
            int index = (int)view * (FirstRun + runFrames) + number;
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
            bool isSpecial = number >= FirstSpecial && number < FirstRun;
            return isSpecial
                ? frameName + "_" + special + (number >= FirstRun - biteFrames ? "_2" : "_1")
                : frameName + "_" + view.ToString().ToLowerInvariant() + "_" + (number + 1);
        }
    }
}
