using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Logic
{
    /// <summary>Interactable kinds in tie-break order (earlier wins an exact tie).</summary>
    public enum InteractKind { Restaurant, Portal, Kiosk, Person, Holo, WishBoard, Bottle, Cat, Puddle, Bench, Vending, Signpost, Gate }

    public struct FocusCandidate
    {
        public int Index;
        public InteractKind Kind;
        public Rect Zone;
        public bool Ellipse;
        public bool Enabled;
    }

    public static class FocusRules
    {
        public static bool Contains(in FocusCandidate c, Vector2 p)
        {
            if (!c.Ellipse) return c.Zone.Contains(p);
            var rx = c.Zone.width * 0.5f;
            var ry = c.Zone.height * 0.5f;
            if (rx <= 0 || ry <= 0) return false;
            var d = (p - c.Zone.center);
            return d.x * d.x / (rx * rx) + d.y * d.y / (ry * ry) <= 1f;
        }

        /// <summary>The candidate whose zone holds the foot point; the nearest zone centre wins, then the kind order.</summary>
        public static int Pick(Vector2 foot, IReadOnlyList<FocusCandidate> candidates)
        {
            var best = -1;
            var bestD = float.MaxValue;
            var bestKind = int.MaxValue;
            for (var i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (!c.Enabled || !Contains(c, foot)) continue;
                var d = (c.Zone.center - foot).sqrMagnitude;
                if (d < bestD - 1e-6f || (Mathf.Abs(d - bestD) <= 1e-6f && (int)c.Kind < bestKind))
                {
                    best = c.Index;
                    bestD = d;
                    bestKind = (int)c.Kind;
                }
            }
            return best;
        }
    }
}
