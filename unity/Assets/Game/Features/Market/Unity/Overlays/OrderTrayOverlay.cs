using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>The Order Tray: the dishes picked for a demo order, with − / + / Remove (GDD, Order Tray; targets ui-order-tray*).</summary>
    public sealed class OrderTrayOverlay : Overlay
    {
        RectTransform inner, empty;
        TextMeshProUGUI hint, count;
        ScrollRect scroll;
        RectTransform content, bar;
        readonly List<TrayRows.Row> rows = new List<TrayRows.Row>();

        protected override void Build()
        {
            BuildFrame("cream");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            HeaderTitle(Art.Icon("tray"), 96, "Order Tray", null, Palette.Ink, 48, Palette.Ink);

            hint = Ui.Text(inner, "Place your order at any Order Portal.", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Hint");
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            count = Ui.Text(inner, "", false, 48, Palette.InkSoft, TextAlignmentOptions.Right, 60, "Count");
            count.textWrappingMode = TextWrappingModes.NoWrap;
            scroll = ScrollRegion(inner, "Lines", out content, out bar);
            empty = TrayRows.Empty(inner);

            Focus.Moved = b => { if (b != null && b != CloseButton) ScrollIntoView(scroll, b.Rect); };
            Host.Tray.Changed += () => { if (IsOpen) Rebuild(false); };
        }

        int openedFrame;

        public override void OnOpen()
        {
            openedFrame = Time.frameCount;
            Rebuild(true);
        }

        public override void Relayout()
        {
            base.Relayout();
            Rebuild(false);
        }

        void Rebuild(bool fresh)
        {
            var keep = fresh ? (-1, 0) : TrayRows.FocusKey(rows, Focus.Current);
            var closeFocused = !fresh && Focus.Current == CloseButton;
            var m = Host.Metrics;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            var tray = Host.Tray;
            hint.rectTransform.TopLeft(48, 200, iw - 96 - 360, 60);
            count.rectTransform.TopLeft(iw - 48 - 360, 200, 360, 60);
            count.text = tray.Count + " of " + OrderTray.MaxLines + " dishes";
            Focus.Clear();
            var isEmpty = tray.Count == 0;
            Ui.SetActive(empty, isEmpty);
            Ui.SetActive(scroll, !isEmpty);
            Ui.SetActive(hint, !isEmpty);
            Ui.SetActive(count, !isEmpty);
            if (isEmpty)
            {
                rows.Clear();
                OverlayParts.ClearNow(content);
                empty.TopLeft(0, 280, iw, ih - 280);
                bar.gameObject.SetActive(false);
                Focus.Add(CloseButton);
                Focus.Set(CloseButton);
                return;
            }
            var top = 292f;
            TrayRows.Place(scroll, bar, 48, top, iw - 48 - 48, ih - 40 - top);
            TrayRows.Build(Host, content, iw - 48 - 48 - 56, 180, rows, Focus);
            if (fresh) TrayRows.ToTop(scroll);
            Focus.Add(CloseButton);
            if (closeFocused) Focus.Set(CloseButton);
            else Focus.Set(TrayRows.Restore(rows, keep) ?? (rows.Count > 0 ? rows[0].Minus : CloseButton));
        }

        public override void Tick(float dt)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            // The O that opened the tray is not also read as closing it.
            if (kb != null && kb.oKey.wasPressedThisFrame && Time.frameCount != openedFrame) Host.CloseTop();
        }
    }

    /// <summary>The tray's rows and empty state, shared by the Order Tray and the Order Portal's Order tab.</summary>
    internal static class TrayRows
    {
        public sealed class Row
        {
            public DishRecord Dish;
            public UiButton Minus, Plus, Remove;
        }

        /// <summary>The scroll view inset 28 so focus rings show; the scrollbar sits at the right edge.</summary>
        /// <summary>Puts a scroll region back at its top, with its scrollbar in step (a stale bar value would scroll the content).</summary>
        public static void ToTop(ScrollRect sr)
        {
            if (sr == null) return;
            sr.content.anchoredPosition = Vector2.zero;
            if (sr.verticalScrollbar != null) sr.verticalScrollbar.SetValueWithoutNotify(1f);
            sr.StopMovement();
        }

        public static void Place(ScrollRect scroll, RectTransform bar, float x, float y, float w, float h)
        {
            ((RectTransform)scroll.transform).TopLeft(x - 28, y - 28, w + 28, h + 28);
            bar.TopLeft(x + w - 24, y, 24, h);
        }

        public static RectTransform Empty(RectTransform parent)
        {
            var empty = Ui.Rect("Empty", parent);
            var col = empty.gameObject.AddComponent<VerticalLayoutGroup>();
            col.spacing = 24;
            col.childAlignment = TextAnchor.UpperCenter;
            col.childControlWidth = col.childControlHeight = true;
            col.childForceExpandWidth = col.childForceExpandHeight = false;
            var icon = Ui.Icon(empty, "tray", Palette.EmptyHeart, 192);
            Ui.Size(icon, 192, 192);
            var h2 = Ui.Text(empty, "Your tray is empty.", true, 72, Palette.Ink, TextAlignmentOptions.Center, 68, "H2");
            h2.textWrappingMode = TextWrappingModes.NoWrap;
            var b = Ui.Text(empty, "Add dishes from any menu.", false, 52, Palette.InkSoft, TextAlignmentOptions.Center, 60, "Body");
            b.textWrappingMode = TextWrappingModes.NoWrap;
            return empty;
        }

        /// <summary>Builds one cloth row per tray line (in add order) into the scroll content; returns the content height.</summary>
        public static float Build(IMarketHost host, RectTransform content, float width, float minH, List<Row> rows, FocusGroup focus)
        {
            rows.Clear();
            OverlayParts.ClearNow(content);
            var art = host.Art;
            var y = 28f;
            const float x = 28f;
            foreach (var line in host.Tray.Lines)
            {
                var dish = line.Dish;
                var row = Ui.Sliced(content, "panels/panel_cloth", "Line " + dish.Id).rectTransform;
                var em = Ui.Image(row, art.PackageImage(dish.Restaurant.Emblem), "Emblem");
                var plate = Ui.Solid(row, Palette.CreamShade, "Plate");
                var dishImg = Ui.Image(plate.rectTransform, art.PackageImage(dish.Image), "Art");
                dishImg.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));

                var remove = UiButton.Create(row, "Remove");
                remove.WithLabel("Remove", "close");
                var removeW = Mathf.Ceil(remove.Label.GetPreferredValues("Remove").x) + 48 + 16 + 72;
                var plus = UiButton.Create(row, "Plus");
                plus.WithLabel(null, "plus");
                var minus = UiButton.Create(row, "Minus");
                minus.WithLabel(null, "minus");
                var qty = Ui.Text(row, "×" + line.Qty, false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "Qty");
                qty.textWrappingMode = TextWrappingModes.NoWrap;

                var right = width - 32;
                var removeX = right - removeW;
                var plusX = removeX - 24 - 132;
                var qtyX = plusX - 24 - 72;
                var minusX = qtyX - 24 - 132;
                var textX = 32 + 64 + 24 + 120 + 24;
                // Narrow screens: the controls drop under the dish so the name keeps its width.
                var stacked = minusX - 24 - textX < 360;
                var textW = (stacked ? right : minusX - 24) - textX;

                var name = Ui.Text(row, dish.Name, false, 52, Palette.Ink, TextAlignmentOptions.TopLeft, 60, "Name");
                var lines = Mathf.Min(2, OverlayParts.LineCount(name, textW));
                name.maxVisibleLines = 2;
                name.overflowMode = TextOverflowModes.Ellipsis;
                var place = Ui.Text(row, dish.Restaurant.Name, false, 48, Palette.InkSoft, TextAlignmentOptions.TopLeft, 56, "Restaurant");
                place.textWrappingMode = TextWrappingModes.NoWrap;
                var textH = lines * 60 + 56;
                var topH = Mathf.Max(stacked ? 120 : 132, textH);
                var h = Mathf.Max(minH, 24 + topH + (stacked ? 16 + 132 : 0) + 32);
                row.TopLeft(x, y, width, h);
                var mid = stacked ? 24 + topH / 2f : 24 + (h - 56) / 2f; // centre of the dish block inside the cloth (24 top border, 32 bottom)
                var ctrlTop = stacked ? 24 + topH + 16 : mid - 66;
                em.rectTransform.TopLeft(32, mid - 32, 64, 64);
                plate.rectTransform.TopLeft(32 + 64 + 24, mid - 60, 120, 120);
                name.rectTransform.TopLeft(textX, mid - textH / 2, textW, lines * 60);
                place.rectTransform.TopLeft(textX, mid - textH / 2 + lines * 60, textW, 56);
                minus.Rect.TopLeft(minusX, ctrlTop, 132, 132);
                qty.rectTransform.TopLeft(qtyX, ctrlTop + 36, 72, 60);
                plus.Rect.TopLeft(plusX, ctrlTop, 132, 132);
                remove.Rect.TopLeft(removeX, ctrlTop, removeW, 132);

                plus.SetInteractable(line.Qty < OrderTray.MaxQty);
                if (plus.IconImage != null && line.Qty >= OrderTray.MaxQty) plus.IconImage.color = Palette.Disabled;
                minus.OnClick = () => host.StepOrder(dish, -1);
                plus.OnClick = () => host.StepOrder(dish, 1);
                remove.OnClick = () => host.RemoveFromOrder(dish);
                focus.Add(minus);
                focus.Add(plus);
                focus.Add(remove);
                rows.Add(new Row { Dish = dish, Minus = minus, Plus = plus, Remove = remove });
                y += h + 16;
            }
            content.sizeDelta = new Vector2(0, y - 16 + 28);
            return y;
        }

        /// <summary>(row index, column 0 = −, 1 = +, 2 = Remove) of the focused control, or (−1, 0).</summary>
        public static (int row, int col) FocusKey(List<Row> rows, UiButton current)
        {
            for (var i = 0; i < rows.Count; i++)
            {
                if (rows[i].Minus == current) return (i, 0);
                if (rows[i].Plus == current) return (i, 1);
                if (rows[i].Remove == current) return (i, 2);
            }
            return (-1, 0);
        }

        public static UiButton Restore(List<Row> rows, (int row, int col) key)
        {
            if (key.row < 0 || rows.Count == 0) return null;
            var r = rows[Mathf.Min(key.row, rows.Count - 1)];
            var b = key.col == 0 ? r.Minus : key.col == 1 ? r.Plus : r.Remove;
            return b.Interactable ? b : r.Minus;
        }
    }
}
