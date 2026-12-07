using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Logic
{
    /// <summary>Box collision for the market: solid tiles, static prop boxes and moving blockers. Moves slide along walls.</summary>
    public sealed class CollisionWorld
    {
        readonly MarketLayout layout;
        readonly List<Rect> statics = new List<Rect>();
        readonly List<System.Func<Rect>> dynamics = new List<System.Func<Rect>>();
        const float Skin = 0.001f;

        public CollisionWorld(MarketLayout layout) => this.layout = layout;

        public IReadOnlyList<Rect> Statics => statics;

        public void AddStatic(Rect r) => statics.Add(r);

        public void AddDynamic(System.Func<Rect> r) => dynamics.Add(r);

        public void ClearDynamics() => dynamics.Clear();

        public bool Overlaps(Rect box, bool includeDynamics = true) => Overlaps(box, includeDynamics, default);

        /// <summary>As <see cref="Overlaps(Rect, bool)"/>, ignoring moving blockers that already overlap <paramref name="from"/>,
        /// so a walker that ends up on top of the player (e.g. at a district's arrival point) never traps them.</summary>
        bool Overlaps(Rect box, bool includeDynamics, Rect from)
        {
            var x0 = Mathf.FloorToInt(box.xMin + Skin);
            var x1 = Mathf.FloorToInt(box.xMax - Skin);
            var y0 = Mathf.FloorToInt(box.yMin + Skin);
            var y1 = Mathf.FloorToInt(box.yMax - Skin);
            for (var x = x0; x <= x1; x++)
                for (var y = y0; y <= y1; y++)
                    if (layout.IsSolidCell(x, y)) return true;
            for (var i = 0; i < statics.Count; i++)
                if (Hit(statics[i], box)) return true;
            if (includeDynamics)
                for (var i = 0; i < dynamics.Count; i++)
                {
                    var r = dynamics[i]();
                    if (Hit(r, box) && !(from.width > 0 && Hit(r, from))) return true;
                }
            return false;
        }

        static bool Hit(Rect a, Rect b) =>
            a.xMin < b.xMax - Skin && a.xMax > b.xMin + Skin && a.yMin < b.yMax - Skin && a.yMax > b.yMin + Skin;

        /// <summary>Moves a feet box (centre-bottom at <paramref name="feet"/>) by delta, axis by axis, sliding along blockers.</summary>
        public Vector2 MoveAndSlide(Vector2 feet, Vector2 size, Vector2 delta)
        {
            var pos = feet;
            pos = Step(pos, size, new Vector2(delta.x, 0));
            pos = Step(pos, size, new Vector2(0, delta.y));
            return pos;
        }

        Vector2 Step(Vector2 pos, Vector2 size, Vector2 d)
        {
            if (d == Vector2.zero) return pos;
            var target = pos + d;
            var from = BoxAt(pos, size);
            if (!Overlaps(BoxAt(target, size), true, from)) return target;
            // Binary search the furthest free point along the step.
            float lo = 0, hi = 1;
            for (var i = 0; i < 8; i++)
            {
                var mid = (lo + hi) * 0.5f;
                if (Overlaps(BoxAt(pos + d * mid, size), true, from)) hi = mid; else lo = mid;
            }
            return pos + d * lo;
        }

        public static Rect BoxAt(Vector2 feet, Vector2 size) => new Rect(feet.x - size.x * 0.5f, feet.y, size.x, size.y);
    }
}
