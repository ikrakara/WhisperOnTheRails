using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.Core
{
    // Read-only AI data for the F1 overlay. All positions are in world space.
    public interface INpcDebugSource
    {
        string StateName { get; }
        Vector3 DetectCenter { get; }
        float DetectRadius { get; }
        Vector3 RayEnd { get; }
        bool RayClear { get; }
        IReadOnlyList<Vector3> Path { get; }   // world-space cell centres; empty = no path
        Vector3 TargetCell { get; }            // world-space centre of the target cell
        bool RepathThisFrame { get; }          // true only on the frame the path was recalculated
    }
}
