using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Data
{
    public enum NpcView { Side, Front, Back }

    // How one character looks: a picture sheet with 3 rows (side, front, back) and 8 columns
    // (2 x breathing, 4 x walking, 2 x special). It cuts a frame the first time somebody asks for it.
    [CreateAssetMenu(fileName = "NpcLook", menuName = "WhisperOnTheRails/NPC Look")]
    public sealed class NpcLook : ScriptableObject
    {
        public const int WalkFrames = 4;

        private const int Rows = 3;
        private const int Columns = 8;
        private const int FirstWalk = 2;
        private const int FirstSpecial = 6;

        [SerializeField] private Texture2D sheet;
        [SerializeField, Tooltip("The sprite this character has in the scene; one NPCData can serve several characters")]
        private Sprite portrait;
        [SerializeField] private string frameName = "npc";
        [SerializeField, Tooltip("What the last two frames show: attack, hide or alarm")] private string special = "hide";
        [SerializeField, Min(1)] private int cell = 48;
        [SerializeField, Min(1f)] private float pixelsPerUnit = 40f;
        [SerializeField] private Vector2 pivot = new Vector2(0.5f, 0.5f);
        [Min(0.1f)] public float walkFps = 8f;

        private readonly Dictionary<int, Sprite> frames = new Dictionary<int, Sprite>();

        public Sprite Portrait => portrait;
        public Sprite Idle(NpcView view, int frame) => Get(view, frame % 2);
        public Sprite Walk(NpcView view, int frame) => Get(view, FirstWalk + frame % WalkFrames);
        public Sprite Special(NpcView view, int frame) => Get(view, FirstSpecial + frame % 2);

        // The owl never walks, so its sheet has the sleeping pictures there.
        public Sprite Sleep(int frame) => Get(NpcView.Front, FirstWalk + frame % 2);

        private Sprite Get(NpcView view, int column)
        {
            int key = (int)view * Columns + column;
            if (frames.TryGetValue(key, out Sprite sprite) && sprite != null)
                return sprite;

            var area = new Rect(column * cell, (Rows - 1 - (int)view) * cell, cell, cell);
            sprite = Sprite.Create(sheet, area, pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = column >= FirstSpecial
                ? frameName + "_" + special + "_" + (column - FirstSpecial + 1)
                : frameName + "_" + view.ToString().ToLowerInvariant() + "_" + (column + 1);
            frames[key] = sprite;
            return sprite;
        }
    }
}
