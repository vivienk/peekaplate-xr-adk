using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Logic
{
    /// <summary>A* over the market's tile grid (8-way, no corner cutting), smoothed by line of sight.</summary>
    public sealed class PathFinder
    {
        readonly int w, h;
        readonly bool[,] blocked;
        readonly bool[,] solidTile;

        public PathFinder(MarketLayout layout, IReadOnlyList<Rect> propBoxes)
        {
            w = layout.Width;
            h = layout.Height;
            blocked = new bool[w, h];
            solidTile = layout.Solid;
            for (var x = 0; x < w; x++)
                for (var y = 0; y < h; y++)
                    blocked[x, y] = layout.Solid[x, y];
            foreach (var r in propBoxes)
                for (var x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax - 0.001f); x++)
                    for (var y = Mathf.FloorToInt(r.yMin); y <= Mathf.FloorToInt(r.yMax - 0.001f); y++)
                        if (x >= 0 && y >= 0 && x < w && y < h) blocked[x, y] = true;
        }

        public bool IsBlocked(int x, int y) => x < 0 || y < 0 || x >= w || y >= h || blocked[x, y];

        public bool IsWalkable(Vector2 p) => !IsBlocked(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));

        /// <summary>
        /// Returns waypoints from start to goal (goal included), or null when the goal can't be reached.
        /// With <paramref name="nearGoal"/>, a goal whose tile a prop overlaps (an interactable's zone beside it)
        /// is reached through the nearest free tile, then a last straight step.
        /// </summary>
        public List<Vector2> Find(Vector2 start, Vector2 goal, bool nearGoal = false)
        {
            var s = new Vector2Int(Mathf.FloorToInt(start.x), Mathf.FloorToInt(start.y));
            var g = new Vector2Int(Mathf.FloorToInt(goal.x), Mathf.FloorToInt(goal.y));
            if (IsBlocked(g.x, g.y))
            {
                if (!nearGoal || g.x < 0 || g.y < 0 || g.x >= w || g.y >= h || solidTile[g.x, g.y]) return null;
                var near = NearestFree(g);
                if (near == g) return null;
                var via = Find(start, new Vector2(near.x + 0.5f, near.y + 0.5f));
                if (via != null) via.Add(goal);
                return via;
            }
            if (IsBlocked(s.x, s.y)) s = NearestFree(s);
            var open = new List<Vector2Int> { s };
            var came = new Dictionary<Vector2Int, Vector2Int>();
            var gScore = new Dictionary<Vector2Int, float> { [s] = 0 };
            var closed = new HashSet<Vector2Int>();
            while (open.Count > 0)
            {
                var bestI = 0;
                var best = float.MaxValue;
                for (var i = 0; i < open.Count; i++)
                {
                    var f = gScore[open[i]] + Heuristic(open[i], g);
                    if (f < best) { best = f; bestI = i; }
                }
                var cur = open[bestI];
                open.RemoveAt(bestI);
                if (cur == g) return Smooth(Rebuild(came, cur, start, goal));
                closed.Add(cur);
                for (var dx = -1; dx <= 1; dx++)
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var n = new Vector2Int(cur.x + dx, cur.y + dy);
                        if (IsBlocked(n.x, n.y) || closed.Contains(n)) continue;
                        if (dx != 0 && dy != 0 && (IsBlocked(cur.x + dx, cur.y) || IsBlocked(cur.x, cur.y + dy))) continue;
                        var cost = gScore[cur] + (dx != 0 && dy != 0 ? 1.4142f : 1f);
                        if (gScore.TryGetValue(n, out var old) && old <= cost) continue;
                        gScore[n] = cost;
                        came[n] = cur;
                        if (!open.Contains(n)) open.Add(n);
                    }
            }
            return null;
        }

        Vector2Int NearestFree(Vector2Int c)
        {
            for (var r = 1; r < 2; r++)
                foreach (var d in new[] { new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(0, 1) })
                    if (!IsBlocked(c.x + d.x, c.y + d.y)) return c + d;
            for (var r = 1; r < 4; r++)
                for (var dx = -r; dx <= r; dx++)
                    for (var dy = -r; dy <= r; dy++)
                        if (!IsBlocked(c.x + dx, c.y + dy)) return new Vector2Int(c.x + dx, c.y + dy);
            return c;
        }

        static float Heuristic(Vector2Int a, Vector2Int b)
        {
            var dx = Mathf.Abs(a.x - b.x);
            var dy = Mathf.Abs(a.y - b.y);
            return Mathf.Max(dx, dy) + 0.4142f * Mathf.Min(dx, dy);
        }

        static List<Vector2> Rebuild(Dictionary<Vector2Int, Vector2Int> came, Vector2Int cur, Vector2 start, Vector2 goal)
        {
            var cells = new List<Vector2> { goal };
            while (came.TryGetValue(cur, out var prev))
            {
                cur = prev;
                cells.Add(new Vector2(cur.x + 0.5f, cur.y + 0.5f));
            }
            if (cells.Count > 1) cells.RemoveAt(cells.Count - 1);
            cells.Add(start);
            cells.Reverse();
            return cells;
        }

        List<Vector2> Smooth(List<Vector2> pts)
        {
            var result = new List<Vector2>();
            var i = 0;
            while (i < pts.Count - 1)
            {
                var j = pts.Count - 1;
                while (j > i + 1 && !LineClear(pts[i], pts[j])) j--;
                result.Add(pts[j]);
                i = j;
            }
            return result;
        }

        /// <summary>True when a path of the player's half-width can run straight between two points.</summary>
        public bool LineClear(Vector2 a, Vector2 b)
        {
            var dist = Vector2.Distance(a, b);
            var steps = Mathf.CeilToInt(dist / 0.1f);
            var perp = dist > 0 ? new Vector2(-(b.y - a.y), b.x - a.x) / dist * 0.35f : Vector2.zero;
            for (var k = 0; k <= steps; k++)
            {
                var p = Vector2.Lerp(a, b, steps == 0 ? 0 : (float)k / steps);
                if (!IsWalkable(p) || !IsWalkable(p + perp) || !IsWalkable(p - perp)) return false;
            }
            return true;
        }
    }
}
