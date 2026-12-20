using System.Collections.Generic;
using PirateGame.Gameplay.Terrain;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("PirateGame.UI.EditMode.Tests")]

namespace PirateGame.Gameplay.AI
{
    internal sealed class AiPilotNavigation
    {
        internal const float Grid = .5f;
        private const int MaxExpanded = 900;
        private readonly Scene scene;
        private readonly List<RaycastHit2D> hits = new(16);
        private readonly List<Vector2Int> frontier = new();
        private readonly Dictionary<Vector2Int,Vector2Int> parents = new();
        private readonly Dictionary<Vector2Int,int> costs = new();
        private readonly HashSet<Vector2Int> closed = new();
        private static readonly Vector2Int[] directions = {
            Vector2Int.right,Vector2Int.up,Vector2Int.left,Vector2Int.down
        };
        private ContactFilter2D filter;

        internal AiPilotNavigation(Scene scene)
        {
            this.scene = scene;
            filter.SetLayerMask(Physics2D.AllLayers);
            filter.useTriggers = false;
        }

        internal static bool IsReachablePoint(Rect bounds,Vector2 point) =>
            float.IsFinite(point.x) && float.IsFinite(point.y) &&
            point.x >= bounds.xMin && point.x <= bounds.xMax &&
            point.y >= bounds.yMin && point.y <= bounds.yMax;

        internal bool SegmentClear(Vector2 from,Vector2 to,Vector2 clearance,Vector2 offset)
        {
            Vector2 delta = to - from;
            hits.Clear();
            Physics2D.BoxCast(from + offset,clearance,0,delta.normalized,filter,hits,delta.magnitude);
            foreach (var hit in hits)
                if (hit.collider && hit.collider.gameObject.scene == scene &&
                    hit.collider.GetComponentInParent<DestructibleTerrain>()) return false;
            return true;
        }

        internal bool Plan(Rect bounds,Vector2 from,Vector2 target,Vector2 clearance,Vector2 offset,List<Vector2> path)
        {
            path.Clear();
            if (!IsReachablePoint(bounds,from) || !IsReachablePoint(bounds,target)) return false;
            if (SegmentClear(from,target,clearance,offset)) { path.Add(target); return true; }

            frontier.Clear();
            parents.Clear();
            costs.Clear();
            closed.Clear();
            var origin = Vector2Int.RoundToInt(from / Grid);
            var destination = Vector2Int.RoundToInt(target / Grid);
            frontier.Add(origin);
            costs.Add(origin,0);
            for (int expanded = 0; expanded < MaxExpanded && frontier.Count > 0; expanded++)
            {
                int best = 0;
                for (int i = 1; i < frontier.Count; i++)
                    if (Score(frontier[i],destination) < Score(frontier[best],destination)) best = i;
                var cell = frontier[best];
                frontier.RemoveAt(best);
                closed.Add(cell);
                Vector2 point = cell == origin ? from : (Vector2)cell * Grid;
                if (SegmentClear(point,target,clearance,offset))
                {
                    path.Add(target);
                    while (cell != origin)
                    {
                        path.Add((Vector2)cell * Grid);
                        cell = parents[cell];
                    }
                    path.Reverse();
                    return true;
                }
                foreach (var direction in directions)
                {
                    var next = cell + direction;
                    var nextPoint = (Vector2)next * Grid;
                    int cost = costs[cell] + 1;
                    if (closed.Contains(next) || !IsReachablePoint(bounds,nextPoint) ||
                        costs.TryGetValue(next,out int old) && old <= cost ||
                        !SegmentClear(point,nextPoint,clearance,offset)) continue;
                    if (!costs.ContainsKey(next)) frontier.Add(next);
                    costs[next] = cost;
                    parents[next] = cell;
                }
            }
            return false;
        }

        private float Score(Vector2Int cell,Vector2Int destination) =>
            costs[cell] + Vector2.Distance(cell,destination);
    }
}
