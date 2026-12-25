using System.Collections.Generic;
using UnityEngine;

namespace WhisperOnTheRails.AI
{
    // Computes shortest 4-directional grid paths using A* with Manhattan distance.
    public static class AStarPathfinder
    {
        private static readonly Vector3Int[] CardinalDirections =
        {
            Vector3Int.up,
            Vector3Int.down,
            Vector3Int.left,
            Vector3Int.right
        };

        private const int MaxNearSteps = 500; // cells looked at when only the way to the nearest place is wanted

        // Null when there is no way. With orNearest the path then ends at the reachable cell closest to the goal
        // (a fox runs to the river bank when the player stands on a stone), or is null when she is there already.
        public static List<Vector3Int> FindPath(GridBuilder grid, Vector3Int start, Vector3Int goal, bool orNearest = false)
        {
            if (grid == null || (!orNearest && !grid.IsWalkable(goal)))
                return null;

            if (start == goal)
                return new List<Vector3Int> { start };

            List<Vector3Int> open = new List<Vector3Int> { start };
            HashSet<Vector3Int> closed = new HashSet<Vector3Int>();
            Dictionary<Vector3Int, int> gScore = new Dictionary<Vector3Int, int> { [start] = 0 };
            Dictionary<Vector3Int, Vector3Int> cameFrom = new Dictionary<Vector3Int, Vector3Int>();

            Vector3Int nearest = start;
            int steps = 0;
            while (open.Count > 0 && (!orNearest || steps++ < MaxNearSteps))
            {
                int bestIndex = 0;
                int bestF = gScore[open[0]] + Manhattan(open[0], goal);

                for (int i = 1; i < open.Count; i++)
                {
                    int candidateF = gScore[open[i]] + Manhattan(open[i], goal);
                    if (candidateF < bestF)
                    {
                        bestF = candidateF;
                        bestIndex = i;
                    }
                }

                Vector3Int current = open[bestIndex];
                if (current == goal)
                    return BuildPath(cameFrom, current);
                if (Manhattan(current, goal) < Manhattan(nearest, goal))
                    nearest = current;

                open.RemoveAt(bestIndex);
                closed.Add(current);

                foreach (Vector3Int dir in CardinalDirections)
                {
                    Vector3Int neighbor = current + dir;
                    if (closed.Contains(neighbor) || !grid.IsWalkable(neighbor))
                        continue;

                    int tentativeG = gScore[current] + 1;
                    if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                    {
                        cameFrom[neighbor] = current;
                        gScore[neighbor] = tentativeG;
                        if (!open.Contains(neighbor))
                            open.Add(neighbor);
                    }
                }
            }

            return orNearest && nearest != start ? BuildPath(cameFrom, nearest) : null;
        }

        private static int Manhattan(Vector3Int a, Vector3Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        private static List<Vector3Int> BuildPath(Dictionary<Vector3Int, Vector3Int> cameFrom, Vector3Int current)
        {
            List<Vector3Int> result = new List<Vector3Int> { current };
            while (cameFrom.ContainsKey(current))
            {
                current = cameFrom[current];
                result.Add(current);
            }

            result.Reverse();
            return result;
        }
    }
}
