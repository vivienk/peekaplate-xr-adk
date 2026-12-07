using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>Every saved dish, grouped by restaurant in market order (GDD, Tasting List; targets ui-tasting-list, ui-tasting-empty).</summary>
    public sealed class TastingOverlay : Overlay
    {
        RectTransform inner;
        ScrollRect scroll;
        RectTransform content, bar;
        RectTransform empty;
        readonly List<UiButton> rows = new List<UiButton>();
        readonly List<string> rowDishIds = new List<string>();
        string lastFocusedDish;

        protected override void Build()
        {
            BuildFrame("cream");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            var head = HeaderTitle(Art.Icon("heart"), 48, "Tasting List", null, Palette.Ink, 48, Palette.Red);
            Ui.InkOutline(head.icon);

            scroll = ScrollRegion(inner, "Body", out content, out bar);

            empty = Ui.Rect("Empty", inner);
            var col = empty.gameObject.AddComponent<VerticalLayoutGroup>();
            col.spacing = 24;
            col.childAlignment = TextAnchor.UpperCenter;
            col.childControlWidth = col.childControlHeight = true;
            col.childForceExpandWidth = col.childForceExpandHeight = false;
            var icon = Ui.Icon(empty, "heart_outline", Palette.EmptyHeart, 192);
            Ui.Size(icon, 192, 192);
            var h2 = Ui.Text(empty, "No dishes saved yet", true, 72, Palette.Ink, TextAlignmentOptions.Center, 68, "H2");
            h2.textWrappingMode = TextWrappingModes.NoWrap;
            var b = Ui.Text(empty, "Open a restaurant menu, pick a dish and press Save dish.\nYour saved dishes gather here.", false, 52,
                Palette.InkSoft, TextAlignmentOptions.Center, 60, "Body");
            Ui.Size(b, -1, 120);

            Focus.Moved = f =>
            {
                if (f != null && rows.Contains(f))
                {
                    lastFocusedDish = rowDishIds[rows.IndexOf(f)];
                    ScrollIntoView(scroll, f.Rect);
                }
            };
        }

        public override void OnOpen() => Rebuild(true);

        public override void Relayout()
        {
            base.Relayout();
            Rebuild(false);
        }

        void Rebuild(bool resetScroll)
        {
            var keepFocus = Focus.Current == CloseButton ? null : lastFocusedDish;
            var closeFocused = Focus.Current == CloseButton;
            Focus.Clear();
            rows.Clear();
            rowDishIds.Clear();
            OverlayParts.ClearNow(content);

            var m = Host.Metrics;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            var saved = Host.Progress.Tasting;
            var isEmpty = saved.Count == 0;
            empty.gameObject.SetActive(isEmpty);
            scroll.gameObject.SetActive(!isEmpty);
            bar.gameObject.SetActive(!isEmpty);
            if (isEmpty)
            {
                empty.TopLeft(0, 300, iw, ih - 300);
                Focus.Add(CloseButton);
                Focus.Set(CloseButton);
                return;
            }

            var bodyW = iw - 48 - 112;
            ((RectTransform)scroll.transform).TopLeft(48 - 32, 192, bodyW + 64, ih - 192 - 24);
            bar.TopLeft(iw - 48 - 24, 200, 24, ih - 200 - 40);
            var colW = (bodyW - 32) / 2f;
            var textX = 24 + 4 + 120 + 24;
            var narrow = Host.Metrics.Narrow;
            // Narrow cards: the heart moves to the top-right corner; names stop 88 short of the edge, the meta line 24.
            var textW = narrow ? colW - textX - 88 : colW - textX - 24 - 16 - 72;
            var metaW = narrow ? colW - textX - 24 : textW + 72;
            var y = 16f;
            var x0 = 32f;
            var first = true;

            foreach (var r in Host.Catalog.Restaurants)
            {
                var dishes = new List<DishRecord>();
                foreach (var id in saved)
                {
                    var d = Host.Catalog.Dish(id);
                    if (d != null && d.Restaurant == r) dishes.Add(d);
                }
                if (dishes.Count == 0) continue;
                if (!first) y += 16;
                first = false;

                var head = Ui.Rect("Group " + r.Id, content);
                head.TopLeft(x0, y, bodyW, 64);
                Ui.Row(head, 16, TextAnchor.MiddleLeft);
                var em = Ui.Image(head, Art.PackageImage(r.Emblem), "Emblem");
                Ui.Size(em, 64, 64);
                var name = Ui.Text(head, r.Name, true, 64, Palette.Ink, TextAlignmentOptions.Left, 64);
                name.textWrappingMode = TextWrappingModes.NoWrap;
                y += 64 + 16;

                for (var i = 0; i < dishes.Count; i += 2)
                {
                    var cells = new List<(UiButton b, TextMeshProUGUI n, TextMeshProUGUI s, Image plate, float th)>();
                    for (var k = i; k < Mathf.Min(i + 2, dishes.Count); k++)
                    {
                        var d = dishes[k];
                        var b = UiButton.Create(content, "Saved " + d.Id, ButtonSkin.Row);
                        b.OnClick = () =>
                        {
                            lastFocusedDish = d.Id;
                            Host.Audio.Ui("sfx-ui-select");
                            Host.OpenDish(d, true);
                        };
                        var body = b.Body.rectTransform;
                        var plate = Ui.Solid(body, Palette.CreamShade, "Plate");
                        var art = Ui.Image(plate.rectTransform, Art.PackageImage(d.Image), "Art");
                        art.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
                        var n = Ui.Text(body, d.Name, false, 52, Palette.Ink, TextAlignmentOptions.TopLeft, 60, "Name");
                        var lines = OverlayParts.LineCount(n, textW);
                        var s = Ui.Text(body, "SAMPLE · " + (d.Price ?? "Price TBA"), false, narrow ? 48 : 52, Palette.InkSoft, TextAlignmentOptions.TopLeft, 60, "Meta");
                        s.textWrappingMode = TextWrappingModes.NoWrap;
                        var heart = Ui.OrangeIcon(body, "heart");
                        if (narrow) heart.rectTransform.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(48, 48));
                        else heart.rectTransform.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-48, 4), new Vector2(48, 48));
                        cells.Add((b, n, s, plate, lines * 60 + 60));
                        rows.Add(b);
                        rowDishIds.Add(d.Id);
                        Focus.Add(b);
                    }
                    var h = 160f;
                    foreach (var c in cells) h = Mathf.Max(h, 24 + Mathf.Max(120, c.th) + 32);
                    for (var k = 0; k < cells.Count; k++)
                    {
                        var c = cells[k];
                        c.b.Rect.TopLeft(x0 + k * (colW + 32), y, colW, h);
                        var ch = h - 56;
                        c.plate.rectTransform.TopLeft(28, 24 + (ch - 120) / 2, 120, 120);
                        var ty = 24 + (ch - c.th) / 2;
                        c.n.rectTransform.TopLeft(textX, ty, textW, c.th - 60);
                        c.s.rectTransform.TopLeft(textX, ty + c.th - 60, metaW, 60);
                    }
                    y += h + 16;
                }
            }
            content.sizeDelta = new Vector2(0, y + 24);
            if (resetScroll) content.anchoredPosition = Vector2.zero;
            Focus.Add(CloseButton);

            var target = closeFocused ? null : rows.Find(b => rowDishIds[rows.IndexOf(b)] == keepFocus);
            if (closeFocused) Focus.Set(CloseButton);
            else Focus.Set(target ?? (rows.Count > 0 ? rows[0] : CloseButton));
        }
    }
}
