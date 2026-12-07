using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>The Peekaplate Kiosk: Wardrobe (raincoat + headwear), Market Guide, and a Passport tab that opens the Passport.</summary>
    public sealed class KioskOverlay : Overlay
    {
        readonly UiButton[] tabs = new UiButton[3];
        readonly Dictionary<UiButton, (Image mark, RectTransform tick)> marks = new Dictionary<UiButton, (Image, RectTransform)>();
        RectTransform guideHost, guide;
        WardrobePanel wardrobe;
        int tab;

        protected override void Build()
        {
            BuildFrame("cream");
            HeaderTitle(Art.Icon("lantern"), 96, "Peekaplate Kiosk", null, Palette.Ink, 48, Palette.Ink);

            // Tabs (top 184, left 32, gap 24).
            var x = 58f;
            string[] labels = { "Wardrobe", "Market Guide", "Passport" };
            string[] icons = { "hanger", "book", "passport" };
            for (var i = 0; i < 3; i++)
            {
                var b = UiButton.Create(Panel, "Tab " + labels[i]);
                b.WithLabel(labels[i], icons[i]);
                var w = b.Label.GetPreferredValues(labels[i]).x + 48 + 16 + 2 * 24 + 40;
                b.Rect.TopLeft(x, 200, w, 132);
                x += w + 24;
                AddMark(b);
                var index = i;
                b.OnClick = () => OnTab(index);
                tabs[i] = b;
            }

            wardrobe = new WardrobePanel(Host, Panel, Flaps[1].rectTransform);

            guideHost = Ui.Rect("GuideHost", Panel).Fill();
            guideHost.SetAsFirstSibling();
            // Keep the header, close button and rail drawn over the content.
            Header.SetAsLastSibling();
            CloseButton.transform.SetAsLastSibling();
        }

        void AddMark(UiButton b)
        {
            var mark = Ui.Sliced(b.Body.rectTransform, "buttons/tab_selected_mark", "Selected");
            mark.rectTransform.Fill();
            mark.transform.SetSiblingIndex(0);
            var tick = Ui.Solid(b.Body.rectTransform, Palette.Ink, "Tick").rectTransform;
            tick.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(28, 28), new Vector2(56, 56));
            var check = Ui.Icon(tick, "check", Palette.Gold);
            check.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
            mark.gameObject.SetActive(false);
            tick.gameObject.SetActive(false);
            marks[b] = (mark, tick);
        }

        void SetSelected(UiButton b, bool on, bool withTick)
        {
            var m = marks[b];
            m.mark.gameObject.SetActive(on);
            m.tick.gameObject.SetActive(on && withTick);
        }

        public override void OnOpen()
        {
            Focus.ShowRing = !Host.TouchMode;
            ShowTab(0);
        }

        public override void Relayout()
        {
            base.Relayout();
            wardrobe.Layout(72, 356);
            wardrobe.SetActive(tab == 0 && IsOpen);
        }

        public override void OnClosed() => wardrobe.SetActive(false);

        /// <summary>0 = Wardrobe, 1 = Market Guide. (Tab 2 opens the Passport overlay.)</summary>
        public void ShowTab(int index)
        {
            if (index == 2)
            {
                Host.Audio.Ui("sfx-ui-select");
                Host.Open(OverlayId.Passport, returnHere: true);
                return;
            }
            tab = index;
            for (var i = 0; i < 3; i++) SetSelected(tabs[i], i == tab, false);
            wardrobe.SetActive(tab == 0);
            if (guide != null) Destroy(guide.gameObject);
            guide = null;
            if (tab == 1) guide = ControlsGuide.Build(guideHost, Host, 348, 8, 40);

            Focus.Clear();
            foreach (var t in tabs) Focus.Add(t);
            if (tab == 0) wardrobe.AddFocus(Focus);
            Focus.Add(CloseButton);
            wardrobe.Refresh();
            Focus.Set(tab == 0 ? wardrobe.CurrentCoat : tabs[1]);
        }

        void OnTab(int index)
        {
            if (index != 2) Host.Audio.Ui("sfx-ui-select");
            if (index == 2) { ShowTab(2); return; }
            if (index == tab) return;
            ShowTab(index);
            Focus.Set(tabs[index]);
        }

        bool TabFocused => System.Array.IndexOf(tabs, Focus.Current) >= 0;

        public override void Navigate(Vector2Int dir)
        {
            // ←/→ on the tab row switch between Wardrobe and Market Guide.
            if (dir.x != 0 && TabFocused)
            {
                var i = System.Array.IndexOf(tabs, Focus.Current) + dir.x;
                if (i >= 0 && i <= 1) { Host.Audio.Ui("sfx-ui-move"); ShowTab(i); Focus.Set(tabs[i]); return; }
            }
            base.Navigate(dir);
        }

        public override void Submit()
        {
            // E on the tab row means "next tab"; Enter/Space press the focused tab.
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (TabFocused && kb != null && kb.eKey.wasPressedThisFrame && tab == 0) { Navigate(Vector2Int.right); return; }
            base.Submit();
        }

        public override void Tick(float dt)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.qKey.wasPressedThisFrame && TabFocused && tab == 1) Navigate(Vector2Int.left);
        }
    }
}
