using System.Collections.Generic;
using Game.Market.Logic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The district tab row of the Passport and the Market Map: "Rain Alley", "Lantern Steps", "Fogline Pier" (icon_signpost),
    /// the selected one on the gold backing. Q/E or ←/→ switch while the row has focus.
    /// </summary>
    public sealed class DistrictTabs
    {
        public readonly UiButton[] Buttons = new UiButton[3];
        readonly Image[] marks = new Image[3];
        readonly System.Action<int> select;
        public int Selected { get; private set; }

        public DistrictTabs(RectTransform parent, float x, float y, System.Action<int> onSelect)
        {
            select = onSelect;
            for (var i = 0; i < 3; i++)
            {
                var b = UiButton.Create(parent, "Tab " + MarketDistricts.Names[i]);
                b.WithLabel(MarketDistricts.Names[i], "signpost");
                var w = Mathf.Ceil(b.Label.GetPreferredValues(MarketDistricts.Names[i]).x + 48 + 16 + 2 * 24 + 40);
                b.Rect.TopLeft(x, y, w, 132);
                x += w + 24;
                var mark = Ui.Sliced(b.Body.rectTransform, "buttons/tab_selected_mark", "Selected");
                mark.rectTransform.Fill();
                mark.transform.SetSiblingIndex(0);
                marks[i] = mark;
                var index = i;
                b.OnClick = () => Pick(index, true);
                Buttons[i] = b;
            }
            Right = x - 24;
        }

        /// <summary>The right edge of the last tab.</summary>
        public float Right { get; }

        public void Set(int index)
        {
            Selected = index;
            for (var i = 0; i < 3; i++) marks[i].gameObject.SetActive(i == index);
        }

        void Pick(int index, bool sound)
        {
            select?.Invoke(index);
        }

        public bool Has(UiButton b) => System.Array.IndexOf(Buttons, b) >= 0;

        /// <summary>Q / E (and ←/→ through <see cref="Step"/>) on the focused tab row: previous / next district.</summary>
        public bool HandleKeys(FocusGroup focus)
        {
            var kb = Keyboard.current;
            if (kb == null || !Has(focus.Current)) return false;
            if (kb.qKey.wasPressedThisFrame) { Step(focus, -1); return true; }
            return false;
        }

        public void Step(FocusGroup focus, int dir)
        {
            var i = (Selected + dir + 3) % 3;
            select?.Invoke(i);
            focus.Set(Buttons[i]);
        }
    }
}
