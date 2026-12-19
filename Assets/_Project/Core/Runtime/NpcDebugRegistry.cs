using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Runtime list of NPCs that feed the F1 overlay. NPCs Add in OnEnable and Remove in OnDisable;
    // the overlay only reads Sources (no Find calls).
    [CreateAssetMenu(menuName = "WhisperOnTheRails/Registries/Npc Debug Registry", fileName = "NpcDebugRegistry")]
    public class NpcDebugRegistry : ScriptableObject
    {
        [NonSerialized] private readonly List<INpcDebugSource> sources = new List<INpcDebugSource>();

        // Readers still null-check each entry with (source as UnityEngine.Object) != null.
        public IReadOnlyList<INpcDebugSource> Sources => sources;

        private void OnEnable()
        {
            // Start clean whenever the asset is loaded.
            sources.Clear();
        }

        public void Add(INpcDebugSource source)
        {
            if ((source as UnityEngine.Object) == null || sources.Contains(source))
            {
                return;
            }
            sources.Add(source);
        }

        public void Remove(INpcDebugSource source)
        {
            if (source != null)
            {
                sources.Remove(source);
            }
        }
    }
}
