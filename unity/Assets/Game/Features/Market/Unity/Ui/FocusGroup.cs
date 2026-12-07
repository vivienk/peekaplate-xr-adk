using System.Collections.Generic;
using UnityEngine;

namespace Game.Market.Unity
{
    /// <summary>Keyboard focus over a screen's buttons. Arrow keys move spatially; the focus ring shows on the focused one.</summary>
    public sealed class FocusGroup
    {
        readonly List<UiButton> items = new List<UiButton>();
        public UiButton Current { get; private set; }
        public bool ShowRing = true;
        public System.Action<UiButton> Moved;

        public IReadOnlyList<UiButton> Items => items;

        public void Clear()
        {
            if (Current != null) Current.SetFocused(false);
            Current = null;
            items.Clear();
        }

        public void Add(UiButton b)
        {
            if (b != null && !items.Contains(b)) items.Add(b);
        }

        public void Remove(UiButton b)
        {
            items.Remove(b);
            if (Current == b) { b.SetFocused(false); Current = null; }
        }

        public void Set(UiButton b)
        {
            if (Current != null) Current.SetFocused(false);
            Current = b;
            if (Current != null) Current.SetFocused(ShowRing);
            Moved?.Invoke(Current);
        }

        public void RefreshRing()
        {
            if (Current != null) Current.SetFocused(ShowRing);
        }

        /// <summary>Moves to the nearest usable item in the direction (screen space, y up). Returns true when focus moved.</summary>
        public bool Move(Vector2Int dir)
        {
            if (Current == null)
            {
                foreach (var i in items) if (Usable(i)) { Set(i); return true; }
                return false;
            }
            var from = Center(Current);
            UiButton best = null;
            var bestScore = float.MaxValue;
            var d = new Vector2(dir.x, dir.y);
            foreach (var i in items)
            {
                if (i == Current || !Usable(i)) continue;
                var v = Center(i) - from;
                var along = Vector2.Dot(v, d);
                if (along <= 1f) continue;
                var across = Mathf.Abs(dir.x != 0 ? v.y : v.x);
                if (across > along * 2f) continue;
                var score = along + across * 2.5f;
                if (score < bestScore) { bestScore = score; best = i; }
            }
            if (best == null) return false;
            Set(best);
            return true;
        }

        public void Submit()
        {
            if (Current != null && Usable(Current)) Current.Press();
        }

        static bool Usable(UiButton b) => b != null && b.isActiveAndEnabled && b.Interactable && b.Focusable;

        static Vector2 Center(UiButton b)
        {
            var corners = new Vector3[4];
            b.Rect.GetWorldCorners(corners);
            return (corners[0] + corners[2]) * 0.5f;
        }
    }
}
