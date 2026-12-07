using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// An Order Portal (GDD, Order Portal and Order ticket; targets ui-order-portal-*, ui-order-ticket): the Order tab with the tray
    /// and "Place demo order", its confirm, the ticket with the XR order code, and a Wardrobe tab.
    /// </summary>
    public sealed class OrderPortalOverlay : Overlay
    {
        enum View { Order, Wardrobe, Confirm, Ticket }

        View view;
        RectTransform inner, orderRoot, empty, ticketRoot, confirm, confirmPanel;
        UiButton orderTab, wardrobeTab, placeButton, confirmBack, confirmPlace;
        readonly Dictionary<UiButton, Image> marks = new Dictionary<UiButton, Image>();
        ScrollRect scroll;
        RectTransform content, bar;
        readonly List<TrayRows.Row> rows = new List<TrayRows.Row>();
        WardrobePanel wardrobe;
        TextMeshProUGUI titleText, subText;
        Image titleIcon;
        OrderTicket ticket;

        protected override void Build()
        {
            BuildFrame("cream");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            var head = HeaderTitle(Art.Icon("portal"), 96, "Order Portal", "", Palette.Ink, 48, Palette.Ink);
            titleText = head.title;
            subText = head.sub;
            titleIcon = head.icon;

            orderTab = Tab("Order", "tray", () => ShowView(View.Order, true));
            wardrobeTab = Tab("Wardrobe", "hanger", () => ShowView(View.Wardrobe, true));
            placeButton = UiButton.Create(inner, "Place demo order", ButtonSkin.Primary);
            placeButton.WithLabel("Place demo order", "bell");
            placeButton.OnClick = ShowConfirm;

            orderRoot = Ui.Rect("OrderTab", inner).Fill();
            scroll = ScrollRegion(orderRoot, "Lines", out content, out bar);
            empty = TrayRows.Empty(orderRoot);

            wardrobe = new WardrobePanel(Host, inner, Flaps[1].rectTransform);

            ticketRoot = Ui.Rect("Ticket", inner).Fill();
            Ui.GetOrAdd<CanvasGroup>(ticketRoot);
            ticketRoot.gameObject.SetActive(false);

            BuildConfirm();

            Focus.Moved = b => { if (b != null && view == View.Order && FindRow(b)) ScrollIntoView(scroll, b.Rect); };
            Host.Tray.Changed += () => { if (IsOpen && view == View.Order) RebuildOrder(false); };
        }

        UiButton Tab(string label, string icon, System.Action onClick)
        {
            var b = UiButton.Create(inner, "Tab " + label);
            var mark = Ui.Sliced(b.Body.rectTransform, "buttons/tab_selected_mark", "Selected");
            mark.rectTransform.Fill();
            mark.transform.SetSiblingIndex(0);
            b.WithLabel(label, icon);
            b.OnClick = () =>
            {
                Host.Audio.Ui("sfx-ui-select");
                onClick();
            };
            marks[b] = mark;
            return b;
        }

        bool FindRow(UiButton b) => rows.Exists(r => r.Minus == b || r.Plus == b || r.Remove == b);

        void BuildConfirm()
        {
            confirm = Ui.Rect("Confirm", Root).Fill();
            var scrim = Ui.Solid(confirm, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0.78f), "Scrim");
            scrim.rectTransform.Fill();
            scrim.raycastTarget = true;
            var panelImg = Ui.Sliced(confirm, "panels/panel_cloth", "Panel");
            panelImg.raycastTarget = true;
            confirmPanel = panelImg.rectTransform;
            var v = confirmPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(64, 72, 64, 72);
            v.spacing = 24;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            var fit = confirmPanel.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Ui.Text(confirmPanel, "Place this demo order?", true, 96, Palette.Ink, TextAlignmentOptions.Left, 88, "H1");
            Ui.Text(confirmPanel, "Nothing is paid or sent.", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Body");
            var row = Ui.Rect("Buttons", confirmPanel);
            var hl = Ui.Row(row, 48, TextAnchor.MiddleRight);
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            Ui.Size(row, -1, 132);
            confirmBack = UiButton.Create(row, "Back");
            confirmBack.WithLabel("Back");
            confirmBack.Rect.sizeDelta = new Vector2(Width(confirmBack, false), 132);
            confirmBack.OnClick = HideConfirm;
            confirmPlace = UiButton.Create(row, "Place order", ButtonSkin.Primary);
            confirmPlace.WithLabel("Place order", "bell");
            confirmPlace.Rect.sizeDelta = new Vector2(Width(confirmPlace, true), 132);
            confirmPlace.OnClick = Place;
            confirm.gameObject.SetActive(false);
        }

        static float Width(UiButton b, bool icon) => Mathf.Ceil(b.Label.GetPreferredValues(b.Label.text).x + (icon ? 64 : 0) + 64 + 40);

        // ---------- overlay hooks ----------

        public override void OnOpen()
        {
            ticket = null;
            CloseButton.gameObject.SetActive(true);
            SetHeader("portal", "Order Portal");
            confirm.gameObject.SetActive(false);
            view = View.Order;
            ShowView(View.Order, false);
            Focus.Set(Host.Tray.Count > 0 ? placeButton : orderTab);
        }

        public override void OnClosed()
        {
            confirm.gameObject.SetActive(false);
            wardrobe.SetActive(false);
        }

        void SetHeader(string icon, string title)
        {
            titleIcon.sprite = Art.Icon(icon);
            titleText.text = title;
            subText.text = Host.DistrictName;
        }

        public override void Relayout()
        {
            base.Relayout();
            var m = Host.Metrics;
            var iw = m.PanelWidth(PanelCap) - 48;
            var x = 48f;
            foreach (var t in new[] { orderTab, wardrobeTab })
            {
                var w = Mathf.Ceil(t.Label.GetPreferredValues(t.Label.text).x) + 48 + 16 + 2 * 24 + 40;
                t.Rect.TopLeft(x, 200, w, 132);
                x += w + 24;
            }
            var pw = Width(placeButton, true);
            placeButton.Rect.TopLeft(iw - 48 - pw, 200, pw, 132);
            wardrobe.Layout(48, 350);
            var cw = Mathf.Min(1000, m.W - 96);
            confirmPanel.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(m.SafeCenterX - m.W / 2f, -300), new Vector2(cw, confirmPanel.sizeDelta.y));
            if (view == View.Order || view == View.Confirm) RebuildOrder(false);
            if (view == View.Ticket && ticket != null) BuildTicket(false);
            Refresh();
            if (view == View.Confirm) ConfirmFocus(Focus.Current == confirmPlace ? confirmPlace : confirmBack);
        }

        void ShowView(View v, bool focusTab)
        {
            view = v;
            var ticketView = v == View.Ticket;
            Ui.SetActive(orderTab, !ticketView);
            Ui.SetActive(wardrobeTab, !ticketView);
            Ui.SetActive(placeButton, v == View.Order || v == View.Confirm);
            Ui.SetActive(orderRoot, v == View.Order || v == View.Confirm);
            wardrobe.SetActive(v == View.Wardrobe);
            Ui.SetActive(ticketRoot, ticketView);
            marks[orderTab].gameObject.SetActive(v != View.Wardrobe);
            marks[wardrobeTab].gameObject.SetActive(v == View.Wardrobe);
            Focus.Clear();
            if (ticketView) return;
            Focus.Add(orderTab);
            Focus.Add(wardrobeTab);
            if (v == View.Wardrobe)
            {
                wardrobe.Refresh();
                wardrobe.AddFocus(Focus);
                Focus.Add(CloseButton);
                Focus.Set(focusTab ? wardrobeTab : wardrobe.CurrentCoat);
                return;
            }
            RebuildOrder(true);
            if (focusTab) Focus.Set(orderTab);
        }

        void RebuildOrder(bool fresh)
        {
            var keep = fresh ? (-1, 0) : TrayRows.FocusKey(rows, Focus.Current);
            var current = Focus.Current;
            var m = Host.Metrics;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            Focus.Clear();
            Focus.Add(orderTab);
            Focus.Add(wardrobeTab);
            Focus.Add(placeButton);
            var isEmpty = Host.Tray.Count == 0;
            Ui.SetActive(empty, isEmpty);
            Ui.SetActive(scroll, !isEmpty);
            Refresh();
            if (isEmpty)
            {
                rows.Clear();
                OverlayParts.ClearNow(content);
                bar.gameObject.SetActive(false);
                empty.TopLeft(0, 380, iw, ih - 380);
            }
            else
            {
                const float top = 356f;
                TrayRows.Place(scroll, bar, 48, top, iw - 48 - 48, ih - 40 - top);
                TrayRows.Build(Host, content, iw - 48 - 48 - 56, 164, rows, Focus);
                if (fresh) TrayRows.ToTop(scroll);
            }
            Focus.Add(CloseButton);
            if (fresh) return;
            var restored = TrayRows.Restore(rows, keep);
            if (restored != null) Focus.Set(restored);
            else if (current == CloseButton || current == orderTab || current == wardrobeTab || (current == placeButton && placeButton.Interactable)) Focus.Set(current);
            else Focus.Set(isEmpty ? orderTab : rows[0].Minus);
        }

        void Refresh()
        {
            var on = Host.Tray.Count > 0;
            placeButton.SetInteractable(on);
            if (placeButton.Label != null) placeButton.Label.color = on ? Palette.Ink : Palette.Disabled;
            if (placeButton.IconImage != null) placeButton.IconImage.color = on ? Palette.Ink : Palette.Disabled;
        }

        // ---------- confirm and ticket ----------

        void ShowConfirm()
        {
            if (Host.Tray.Count == 0) return;
            Host.Audio.Ui("sfx-portal-open");
            view = View.Confirm;
            confirm.gameObject.SetActive(true);
            confirm.SetAsLastSibling();
            confirmPlace.SetInteractable(true);
            Relayout();
            ConfirmFocus(confirmBack);
            var g = Ui.GetOrAdd<CanvasGroup>(confirm);
            Tween.Run(confirm, "fade", 0.12f, t => g.alpha = t);
        }

        void ConfirmFocus(UiButton b)
        {
            Focus.Clear();
            Focus.Add(confirmBack);
            Focus.Add(confirmPlace);
            Focus.Set(b);
        }

        void HideConfirm()
        {
            Host.Audio.Ui("sfx-portal-close");
            confirm.gameObject.SetActive(false);
            ShowView(View.Order, false);
            Focus.Set(placeButton.Interactable ? placeButton : orderTab);
        }

        void Place()
        {
            if (view != View.Confirm || !confirmPlace.Interactable) return;
            confirmPlace.SetInteractable(false); // one order per confirm, from the first press
            var t = Host.PlaceOrder();
            confirm.gameObject.SetActive(false);
            if (t == null)
            {
                ShowView(View.Order, false);
                return;
            }
            ticket = t;
            ShowView(View.Ticket, false);
            CloseButton.gameObject.SetActive(false);
            SetHeader("ticket", "Order ticket");
            BuildTicket(true);
        }

        void BuildTicket(bool animate)
        {
            OverlayParts.ClearNow(ticketRoot);
            var m = Host.Metrics;
            var narrow = m.Narrow;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            var rightW = narrow ? 560f : 720f;
            var rx = iw - 48 - rightW;
            var lx = 48f;
            var lw = rx - 64 - lx;

            var h1 = Ui.Text(ticketRoot, "Order PP-" + ticket.Number, true, 96, Palette.Ink, TextAlignmentOptions.TopLeft, 88, "OrderNumber");
            h1.textWrappingMode = TextWrappingModes.NoWrap;
            h1.rectTransform.TopLeft(lx, 196, lw, 96);
            var demo = Ui.Text(ticketRoot, "Demo order: nothing is charged or sent.", false, 48, Palette.InkSoft, TextAlignmentOptions.TopLeft, 56, "Demo");
            var demoLines = OverlayParts.LineCount(demo, lw);
            demo.rectTransform.TopLeft(lx, 300, lw, demoLines * 56);

            var listTop = 300 + demoLines * 56 + 12f;
            var sr = ScrollRegion(ticketRoot, "Lines", out var lines, out var lbar);
            var nameSize = narrow ? 48f : 52f;
            var y = 0f;
            foreach (var (dish, qty) in ticket.Lines)
            {
                var row = Ui.Rect("Line " + dish.Id, lines);
                var em = Ui.Image(row, Art.PackageImage(dish.Restaurant.Emblem), "Emblem");
                em.rectTransform.TopLeft(0, 24, 64, 64);
                var plate = Ui.Solid(row, Palette.CreamShade, "Plate");
                plate.rectTransform.TopLeft(64 + 16, 0, 112, 112);
                var art = Ui.Image(plate.rectTransform, Art.PackageImage(dish.Image), "Art");
                art.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(96, 96));
                var q = Ui.Text(row, "×" + qty, true, 72, Palette.Ink, TextAlignmentOptions.Right, 68, "Qty");
                q.textWrappingMode = TextWrappingModes.NoWrap;
                var nx = 64 + 16 + 112 + 24f;
                var nw = lw - 24 - 72 - 16 - nx;
                var lineH = narrow ? 52f : 60f;
                var n = Ui.Text(row, dish.Name, false, nameSize, Palette.Ink, TextAlignmentOptions.Left, lineH, "Name");
                var nl = Mathf.Min(3, OverlayParts.LineCount(n, nw));
                var rowH = Mathf.Max(112f, nl * lineH + 8);
                n.rectTransform.TopLeft(nx, (rowH - nl * lineH) / 2, nw, nl * lineH);
                q.rectTransform.TopLeft(lw - 24 - 72, (rowH - 68) / 2, 72, 68);
                em.rectTransform.TopLeft(0, (rowH - 64) / 2, 64, 64);
                plate.rectTransform.TopLeft(64 + 16, (rowH - 112) / 2, 112, 112);
                row.TopLeft(0, y, lw, rowH);
                y += rowH + 8;
            }
            lines.sizeDelta = new Vector2(0, y);
            var viewH = ih - 40 - listTop;
            ((RectTransform)sr.transform).TopLeft(lx, listTop, lw, viewH);
            lbar.TopLeft(lx + lw - 8, listTop, 24, viewH);
            lbar.gameObject.SetActive(y > viewH);
            if (y <= viewH) sr.verticalScrollbar = null;
            TrayRows.ToTop(sr);

            var codeLabel = Ui.Text(ticketRoot, "XR order code", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "CodeLabel");
            codeLabel.rectTransform.TopLeft(rx, 196, rightW, 60);
            var plateBox = OverlayParts.BorderedBox(ticketRoot, Palette.CreamShade, Palette.Ink, 4, "CodePlate");
            plateBox.rectTransform.TopLeft(rx, 268, rightW, 200);
            var code = Ui.Text(plateBox.rectTransform, ticket.Code, true, narrow ? 104 : 144, Palette.Ink, TextAlignmentOptions.Center, narrow ? 104 : 144, "Code");
            code.characterSpacing = 8f / code.fontSize * 100f; // 8 units of letter-spacing in TMP's em/100 units
            code.textWrappingMode = TextWrappingModes.NoWrap;
            code.enableAutoSizing = true;
            code.fontSizeMin = 72;
            code.fontSizeMax = code.fontSize;
            code.rectTransform.Fill(8, 0, 8, 8);
            var use = Ui.Text(ticketRoot, "Use this code to open your order in the Peekaplate XR table.", false, 52, Palette.Ink, TextAlignmentOptions.TopLeft, 60, "Use");
            var useLines = OverlayParts.LineCount(use, rightW);
            use.rectTransform.TopLeft(rx, 268 + 200 + 24, rightW, useLines * 60);

            var done = UiButton.Create(ticketRoot, "Done", ButtonSkin.Primary);
            done.WithLabel("Done");
            done.Rect.TopLeft(rx, ih - 40 - 132, rightW, 132);
            done.OnClick = () => Host.CloseTop();
            Focus.Clear();
            Focus.Add(done);
            Focus.Set(done);

            if (!animate) return;
            var g = Ui.GetOrAdd<CanvasGroup>(ticketRoot);
            if (Host.Options.ReducedMotion)
            {
                Tween.Run(ticketRoot, "in", 0.12f, t => g.alpha = t);
                return;
            }
            Tween.Run(ticketRoot, "in", 0.3f, t =>
            {
                var e = Tween.EaseOut(t);
                g.alpha = e;
                ticketRoot.anchoredPosition = new Vector2(0, -24 * (1 - e));
            }, () => ticketRoot.anchoredPosition = Vector2.zero);
        }

        // ---------- input ----------

        bool TabFocused => Focus.Current == orderTab || Focus.Current == wardrobeTab;

        public override void Navigate(Vector2Int dir)
        {
            if (dir.x != 0 && TabFocused && (view == View.Order || view == View.Wardrobe))
            {
                SwitchTab(dir.x);
                return;
            }
            base.Navigate(dir);
        }

        void SwitchTab(int dx)
        {
            var next = dx > 0 ? View.Wardrobe : View.Order;
            if (next == view) return;
            Host.Audio.Ui("sfx-ui-move");
            ShowView(next, true);
        }

        public override void Submit()
        {
            var kb = Keyboard.current;
            // On the tab row, E means "next tab" (Enter and Space press the focused tab).
            if (TabFocused && kb != null && kb.eKey.wasPressedThisFrame && !kb.enterKey.wasPressedThisFrame)
            {
                SwitchTab(1);
                return;
            }
            base.Submit();
        }

        public override void Tick(float dt)
        {
            var kb = Keyboard.current;
            if (kb != null && kb.qKey.wasPressedThisFrame && TabFocused) SwitchTab(-1);
        }

        public override bool Back()
        {
            if (view == View.Confirm)
            {
                HideConfirm();
                return true;
            }
            return false;
        }
    }
}
