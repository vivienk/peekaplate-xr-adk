using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// A restaurant's menu: the list of sample dishes and the dish detail (GDD, Restaurant menu and Dish detail;
    /// targets ui-menu-list-*, ui-dish-detail-*). Positions are the mockup's, inside the panel's cloth border.
    /// </summary>
    public sealed class MenuOverlay : Overlay
    {
        enum View { List, Detail }

        RestaurantRecord restaurant;
        int restaurantIndex;
        View view;
        DishRecord dish;
        bool fromTasting;

        RectTransform inner;
        TextMeshProUGUI titleText, cuisineText;
        Image emblem;
        RectTransform titleBox;
        UiButton backButton;

        // list
        RectTransform listRoot;
        ScrollRect listScroll;
        RectTransform listContent, listBar;
        RectTransform footer;
        readonly List<UiButton> rows = new List<UiButton>();
        readonly List<Image> rowHearts = new List<Image>();

        // detail
        RectTransform detailRoot;
        UiButton saveButton, prevButton, nextButton, arButton, addButton, minusButton, plusButton;
        TextMeshProUGUI inOrderText;
        ScrollRect infoScroll;
        Image stampImage;
        int openedFrame;

        protected override void Build()
        {
            BuildFrame("red");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            var t = HeaderTitle(null, 96, "", "", Palette.Cream);
            titleText = t.title;
            cuisineText = t.sub;
            titleBox = (RectTransform)titleText.transform.parent.parent;
            emblem = Ui.Image(titleBox, null, "Emblem");
            emblem.transform.SetSiblingIndex(0);
            Ui.Size(emblem, 96, 96);
            cuisineText.fontSize = 48;
            Ui.SetLineHeight(cuisineText, 52);

            backButton = UiButton.Create(Panel, "Back");
            backButton.Rect.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -48), new Vector2(132, 132));
            backButton.WithLabel(null, "back");
            backButton.OnClick = () =>
            {
                if (!Back()) Host.CloseTop();
            };

            listRoot = Ui.Rect("List", inner);
            listRoot.Fill();
            listScroll = ScrollRegion(listRoot, "Rows", out listContent, out listBar);
            listBar.SetParent(listRoot, false);
            footer = Ui.Rect("Footer", listRoot);
            var fr = Ui.Row(footer, 48, TextAnchor.MiddleLeft);
            fr.childForceExpandWidth = false;
            FooterItem(footer, "E", "Open dish");
            FooterItem(footer, "Esc", "Close menu");

            detailRoot = Ui.Rect("Detail", inner);
            detailRoot.Fill();

            stampImage = Ui.Image(Root, null, "StampLanding");
            stampImage.gameObject.SetActive(false);

            Focus.Moved = b =>
            {
                if (view == View.List && b != null && rows.Contains(b)) ScrollIntoView(listScroll, b.Rect);
            };
            Host.Tray.Changed += () => { if (IsOpen && view == View.Detail) RefreshOrder(); };
        }

        void FooterItem(Transform parent, string key, string label)
        {
            var span = Ui.Rect("Hint " + key, parent);
            Ui.Row(span, 16, TextAnchor.MiddleLeft);
            Ui.KeyCap(span, key);
            var t = Ui.Text(span, label, false, 48, Palette.InkSoft, TextAlignmentOptions.Left, 60);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ---------- public contract ----------

        public void ShowRestaurant(RestaurantRecord r, int index)
        {
            SetRestaurant(r, index);
            view = View.List;
            fromTasting = false;
            dish = null;
            RebuildList(0);
        }

        public void ShowDish(DishRecord d, bool tasting)
        {
            if (d == null) return;
            if (restaurant != d.Restaurant) SetRestaurant(d.Restaurant, Host.Catalog.Restaurants.IndexOf(d.Restaurant));
            fromTasting = tasting;
            dish = d;
            view = View.Detail;
            RebuildDetail();
            Focus.Set(DefaultDetailFocus);
        }

        /// <summary>The earned stamp lands over the header: 1.4 → 1 with a two-frame shake (220 ms), then fades.</summary>
        public void PlayStampLanding(Sprite stamp)
        {
            if (stamp == null) return;
            stampImage.sprite = stamp;
            stampImage.transform.SetAsLastSibling();
            var rt = stampImage.rectTransform;
            var m = Host.Metrics;
            var pw = m.PanelWidth(PanelCap);
            rt.At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(m.SafeCenterX + pw * 0.5f - 330, -40 - 16 - 110), new Vector2(192, 192));
            stampImage.gameObject.SetActive(true);
            stampImage.color = Color.white;
            var reduced = Host.Options.ReducedMotion;
            if (reduced)
            {
                rt.localScale = Vector3.one;
                rt.localEulerAngles = Vector3.zero;
                Tween.Run(stampImage, "land", 0.12f, t => stampImage.color = new Color(1, 1, 1, t));
            }
            else
            {
                Tween.Run(stampImage, "land", 0.22f, t =>
                {
                    var s = Mathf.Lerp(1.4f, 1f, Tween.EaseOut(t));
                    rt.localScale = new Vector3(s, s, 1);
                    rt.localEulerAngles = new Vector3(0, 0, t < 0.5f ? -3f : t < 1f ? 3f : 0f);
                }, () => rt.localEulerAngles = Vector3.zero);
            }
            Tween.Run(stampImage, "fade", 1.5f, t =>
            {
                if (t > 0.8f) stampImage.color = new Color(1, 1, 1, 1f - (t - 0.8f) / 0.2f);
            }, () => stampImage.gameObject.SetActive(false));
        }

        // ---------- overlay hooks ----------

        public override void OnOpen()
        {
            openedFrame = Time.frameCount;
            // Also runs when the AR Portal closes over the detail: the same dish stays, with its save and order state refreshed.
            if (view == View.List) RefreshHearts();
            else
            {
                RefreshSave(false);
                RefreshOrder();
            }
            if (Focus.Current == null)
            {
                if (view == View.List && rows.Count > 0) Focus.Set(rows[0]);
                else if (view == View.Detail) Focus.Set(DefaultDetailFocus);
            }
        }

        public override void Tick(float dt)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (view == View.Detail && dish != null && dish.Xr != null && kb != null && kb.vKey.wasPressedThisFrame && Time.frameCount != openedFrame)
                OpenPortal();
        }

        void OpenPortal()
        {
            Host.Audio.Ui("sfx-ui-select");
            Host.OpenArPortal(dish);
        }

        public override void OnClosed()
        {
            stampImage.gameObject.SetActive(false);
        }

        public override void Relayout()
        {
            base.Relayout();
            if (restaurant == null) return;
            if (view == View.List)
            {
                var focusIndex = Focus.Current != null ? rows.IndexOf(Focus.Current) : 0;
                RebuildList(Mathf.Max(0, focusIndex));
            }
            else
            {
                var key = DetailFocusKey();
                RebuildDetail();
                RestoreDetailFocus(key);
            }
        }

        public override void Navigate(Vector2Int dir)
        {
            if (view == View.List)
            {
                base.Navigate(dir);
                return;
            }
            var inTray = Host.Tray.QtyOf(dish) > 0;
            if (dir.x != 0)
            {
                // ←/→ step dishes; on the − / + pair they move between the two.
                if (inTray && (Focus.Current == minusButton || Focus.Current == plusButton))
                {
                    var to = dir.x > 0 ? plusButton : minusButton;
                    if (to != Focus.Current && to.Interactable) { Focus.Set(to); Host.Audio.Ui("sfx-ui-move"); }
                    return;
                }
                Step(dir.x);
                return;
            }
            var orderControl = inTray ? (Focus.Current == minusButton || !plusButton.Interactable ? minusButton : plusButton) : addButton;
            var list = new List<UiButton> { saveButton };
            if (arButton != null && arButton.gameObject.activeSelf) list.Add(arButton);
            list.AddRange(new[] { orderControl, nextButton, prevButton, backButton, CloseButton });
            var cur = Focus.Current == minusButton || Focus.Current == plusButton ? orderControl : Focus.Current;
            var i = list.IndexOf(cur);
            var j = Mathf.Clamp(i < 0 ? 0 : i + (dir.y < 0 ? 1 : -1), 0, list.Count - 1);
            if (j != i)
            {
                Focus.Set(list[j]);
                Host.Audio.Ui("sfx-ui-move");
            }
        }

        public override bool Back()
        {
            if (view == View.Detail && !fromTasting)
            {
                Host.Audio.Ui("sfx-ui-back");
                view = View.List;
                RebuildList(dish != null ? dish.Index : 0);
                return true;
            }
            return false;
        }

        // ---------- header ----------

        void SetRestaurant(RestaurantRecord r, int index)
        {
            restaurant = r;
            restaurantIndex = index;
            var dye = Palette.DyeName(index);
            SetFlapSprites(dye);
            var textColor = Palette.OnDye(dye);
            titleText.text = r.Name;
            titleText.color = textColor;
            cuisineText.text = r.Cuisine + " · " + MarketDistricts.NameOf(r.District);
            cuisineText.color = textColor;
            if (backButton != null && backButton.IconImage != null) backButton.IconImage.color = Palette.Ink;
            emblem.sprite = Art.PackageImage(r.Emblem);
        }

        void SetHeaderMode(bool detail)
        {
            titleBox.offsetMin = new Vector2(detail ? 184 : 24, titleBox.offsetMin.y);
            backButton.gameObject.SetActive(detail);
            FitSubtitle();
        }

        /// <summary>"cuisine · district" stays on one line inside the main flap (it shrinks a little on narrow screens rather than run under the next flap).</summary>
        void FitSubtitle()
        {
            if (cuisineText == null || HeaderMain == null) return;
            cuisineText.fontSize = 48;
            emblem.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();
            var avail = HeaderMain.rect.width - titleBox.offsetMin.x - 24 - 96 - 24;
            var w = cuisineText.GetPreferredValues(cuisineText.text, 4000, 200).x;
            if (avail <= 0 || w <= avail) return;
            // Long lines on narrow screens: give the line the emblem's room first, then shrink it a little.
            if (48 * avail / w < 44)
            {
                emblem.gameObject.SetActive(false);
                avail += 96 + 24;
            }
            if (w > avail) cuisineText.fontSize = Mathf.Max(40, Mathf.Floor(48 * avail / w));
        }

        // ---------- list ----------

        void RebuildList(int focusIndex)
        {
            SetHeaderMode(false);
            listRoot.gameObject.SetActive(true);
            detailRoot.gameObject.SetActive(false);
            Focus.Clear();
            rows.Clear();
            rowHearts.Clear();
            OverlayParts.ClearNow(listContent);

            var m = Host.Metrics;
            var narrow = m.Narrow;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            var touch = Host.TouchMode;
            // The key footer shows for keyboards only; touch and a headset's pointer get the room back.
            var keys = !touch && !Host.HeadsetPointer;
            var bottom = keys ? 112 : 8;
            ((RectTransform)listScroll.transform).TopLeft(0, 152, iw, ih - 152 - bottom);
            listBar.TopLeft(iw - 32 - 24, 184, 24, ih - 184 - (keys ? 128 : 24));
            footer.TopLeft(48, ih - 24 - 80, iw - 96, 80);
            footer.gameObject.SetActive(keys);

            var colW = (iw - 32 - 72 - 32) / 2f;
            var art = narrow ? 112f : 160f;
            var artScale = narrow ? 96f : 144f;
            var nameSize = narrow ? 48f : 52f;
            var nameLine = narrow ? 52f : 60f;
            var textX = 24 + 8 + art + 24;
            var textW = colW - textX - 24 - 24 - 96;

            // Build, then measure each row's text to size the grid rows (a grid row is as tall as its taller cell).
            var heights = new List<float>();
            var cells = new List<(UiButton b, TextMeshProUGUI name, RectTransform meta, Image plate, Image heart, float textH)>();
            foreach (var d in restaurant.Dishes)
            {
                var dd = d;
                var b = UiButton.Create(listContent, "Dish " + d.Id, ButtonSkin.Row);
                b.OnClick = () =>
                {
                    Host.Audio.Ui("sfx-ui-select");
                    ShowDish(dd, false);
                };
                var body = b.Body.rectTransform;
                var plate = Ui.Solid(body, Palette.CreamShade, "Plate");
                var dishImg = Ui.Image(plate.rectTransform, Art.PackageImage(d.Image), "Art");
                dishImg.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(artScale, artScale));
                var name = Ui.Text(body, d.Name, false, nameSize, Palette.Ink, TextAlignmentOptions.TopLeft, nameLine, "Name");
                var lines = Mathf.Min(2, OverlayParts.LineCount(name, textW));
                name.maxVisibleLines = 2;
                name.overflowMode = TextOverflowModes.Ellipsis;
                var meta = Ui.Rect("Meta", body);
                Ui.Row(meta, 16, TextAnchor.MiddleLeft);
                OverlayParts.Tag(meta);
                var price = Ui.Text(meta, d.Price ?? "Price TBA", false, 48, Palette.InkSoft, TextAlignmentOptions.Left, 60, "Price");
                price.textWrappingMode = TextWrappingModes.NoWrap;
                var heart = Ui.OrangeIcon(body, "heart");
                heart.rectTransform.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-56, -48), new Vector2(48, 48));
                var textH = lines * nameLine + 8 + 72;
                cells.Add((b, name, meta, plate, heart, textH));
                rows.Add(b);
                rowHearts.Add(heart);
                Focus.Add(b);
            }

            var y = 32f;
            for (var i = 0; i < cells.Count; i += 2)
            {
                var h = 24 + Mathf.Max(art, cells[i].textH) + 32;
                if (i + 1 < cells.Count) h = Mathf.Max(h, 24 + Mathf.Max(art, cells[i + 1].textH) + 32);
                h = Mathf.Max(h, 208);
                for (var k = i; k < Mathf.Min(i + 2, cells.Count); k++)
                {
                    var c = cells[k];
                    var x = 32 + (k - i) * (colW + 32);
                    c.b.Rect.TopLeft(x, y, colW, h);
                    var contentH = h - 24 - 32;
                    c.plate.rectTransform.TopLeft(32, 24 + (contentH - art) / 2, art, art);
                    var ty = 24 + (contentH - c.textH) / 2;
                    c.name.rectTransform.TopLeft(textX, ty, textW, c.textH - 80);
                    c.meta.TopLeft(textX, ty + c.textH - 72, textW + 96, 72);
                }
                heights.Add(h);
                y += h + 16;
            }
            listContent.sizeDelta = new Vector2(0, y - 16 + 32);
            listContent.anchoredPosition = Vector2.zero;
            CloseButton.Focusable = true;
            Focus.Add(CloseButton);
            RefreshHearts();
            if (rows.Count > 0) Focus.Set(rows[Mathf.Clamp(focusIndex, 0, rows.Count - 1)]);
        }

        void RefreshHearts()
        {
            if (restaurant == null) return;
            for (var i = 0; i < rowHearts.Count && i < restaurant.Dishes.Count; i++)
                if (rowHearts[i] != null) rowHearts[i].gameObject.SetActive(Host.Progress.IsSaved(restaurant.Dishes[i].Id));
        }

        // ---------- detail ----------

        void Step(int dir)
        {
            if (restaurant == null || dish == null) return;
            var n = restaurant.Dishes.Count;
            var i = ((dish.Index + dir) % n + n) % n;
            var key = DetailFocusKey();
            dish = restaurant.Dishes[i];
            RebuildDetail();
            RestoreDetailFocus(key);
            Host.Audio.Ui("sfx-ui-move");
        }

        UiButton DefaultDetailFocus => Host.Tray.QtyOf(dish) <= 0 ? addButton : plusButton.Interactable ? plusButton : minusButton;

        string DetailFocusKey()
        {
            var f = Focus.Current;
            if (f == null) return null;
            if (f == addButton || f == minusButton || f == plusButton) return "order";
            return f.name;
        }

        void RestoreDetailFocus(string key)
        {
            UiButton b = null;
            if (key == "order" || key == null) b = DefaultDetailFocus;
            else foreach (var x in new[] { saveButton, arButton, nextButton, prevButton, backButton, CloseButton }) if (x != null && x.name == key) b = x;
            Focus.Set(b != null && b.gameObject.activeSelf ? b : DefaultDetailFocus);
        }

        void RebuildDetail()
        {
            SetHeaderMode(true);
            listRoot.gameObject.SetActive(false);
            detailRoot.gameObject.SetActive(true);
            Focus.Clear();
            OverlayParts.ClearNow(detailRoot);

            var m = Host.Metrics;
            var narrow = m.Narrow;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            var leftW = narrow ? 432f : 384f;
            var gap = narrow ? 40f : 64f;
            var colGap = narrow ? 12f : 16f;
            var x0 = 48f;
            var y = 200f;

            // Left column: art plate, prev / counter / next, View in AR Portal, Save.
            var plateH = narrow ? 208f : 240f;
            var plate = Ui.Solid(detailRoot, Palette.CreamShade, "Plate");
            plate.rectTransform.TopLeft(x0, y, leftW, plateH);
            var art = Ui.Image(plate.rectTransform, Art.PackageImage(dish.Image), "Art");
            art.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(192, 192));
            y += plateH + colGap;

            prevButton = UiButton.Create(detailRoot, "Prev");
            prevButton.WithLabel(null, "chev_left");
            prevButton.Rect.TopLeft(x0, y, 132, 132);
            prevButton.OnClick = () => Step(-1);
            nextButton = UiButton.Create(detailRoot, "Next");
            nextButton.WithLabel(null, "chev_right");
            nextButton.Rect.TopLeft(x0 + leftW - 132, y, 132, 132);
            nextButton.OnClick = () => Step(1);
            var counter = Ui.Text(detailRoot, (dish.Index + 1) + "/" + restaurant.Dishes.Count, false, 48, Palette.Ink, TextAlignmentOptions.Center, 48, "Counter");
            counter.textWrappingMode = TextWrappingModes.NoWrap;
            counter.rectTransform.TopLeft(x0 + 132, y + 36, leftW - 264, 60);
            y += 132 + colGap;

            arButton = UiButton.Create(detailRoot, "ViewAr");
            arButton.WithLabel("View in AR Portal", "portal");
            arButton.Rect.TopLeft(x0, y, leftW, 132);
            arButton.OnClick = OpenPortal;
            arButton.gameObject.SetActive(dish.Xr != null);
            if (dish.Xr != null) y += 132 + colGap;

            saveButton = UiButton.Create(detailRoot, "Save", ButtonSkin.Primary);
            saveButton.WithLabel("Save dish", "heart_outline");
            Ui.InkOutline(saveButton.IconImage);
            saveButton.Rect.TopLeft(x0, y, leftW, 132);
            saveButton.OnClick = () =>
            {
                Host.ToggleSave(dish);
                RefreshSave(true);
            };

            // Right column: one scroll region (name, meta + order control, description, chips), as in the target.
            var rx = x0 + leftW + gap;
            var rw = iw - 48 - rx;
            var top = 200f;
            var viewH = ih - 40 - top;
            infoScroll = ScrollRegion(detailRoot, "Info", out var content, out var bar);
            var contentH = BuildRight(content, rw, narrow, colGap);
            var scrolling = contentH > viewH;
            if (scrolling)
            {
                OverlayParts.ClearNow(content);
                contentH = BuildRight(content, rw - 56, narrow, colGap);
            }
            // The view reaches 28 past the content on the left and top so focus rings are not clipped.
            ((RectTransform)infoScroll.transform).TopLeft(rx - 28, top - 28, rw + 28, viewH + 28);
            content.sizeDelta = new Vector2(0, contentH + 28);
            content.anchoredPosition = Vector2.zero;
            bar.TopLeft(rx + rw - 24, top, 24, viewH);
            bar.gameObject.SetActive(scrolling);
            infoScroll.verticalScrollbar = scrolling ? infoScroll.verticalScrollbar : null;
            TrayRows.ToTop(infoScroll);

            foreach (var b in new[] { saveButton, arButton, addButton, minusButton, plusButton, nextButton, prevButton, backButton, CloseButton })
                if (b != null) Focus.Add(b);
            RefreshSave(false);
            RefreshOrder();
        }

        /// <summary>Name, the SAMPLE / price / order row and the info block, offset 28 inside the scroll view. Returns the height.</summary>
        float BuildRight(RectTransform content, float rw, bool narrow, float colGap)
        {
            const float ox = 28f;
            var y = 28f;
            var nameSize = narrow ? 80f : 96f;
            var nameLine = narrow ? 76f : 88f;
            var name = Ui.Text(content, dish.Name, true, nameSize, Palette.Ink, TextAlignmentOptions.TopLeft, nameLine, "DishName");
            var nameLines = OverlayParts.LineCount(name, rw);
            name.rectTransform.TopLeft(ox, y, rw, nameLines * nameLine);
            y += nameLines * nameLine + colGap;

            var meta = Ui.Rect("Meta", content);
            Ui.Row(meta, 12, TextAnchor.MiddleLeft);
            OverlayParts.Tag(meta);
            var price = Ui.Text(meta, dish.Price ?? "Price TBA", false, 48, Palette.Ink, TextAlignmentOptions.Left, 60, "Price");
            price.textWrappingMode = TextWrappingModes.NoWrap;

            addButton = UiButton.Create(content, "AddToOrder", ButtonSkin.Primary);
            addButton.WithLabel("Add to order", "tray");
            addButton.OnClick = () => Host.AddToOrder(dish);
            var addW = Mathf.Ceil(addButton.Label.GetPreferredValues("Add to order").x) + 48 + 16 + 2 * 48 + 32;
            minusButton = UiButton.Create(content, "Minus");
            minusButton.WithLabel(null, "minus");
            minusButton.OnClick = () => Host.StepOrder(dish, -1);
            plusButton = UiButton.Create(content, "Plus");
            plusButton.WithLabel(null, "plus");
            plusButton.OnClick = () => Host.StepOrder(dish, 1);
            inOrderText = Ui.Text(content, "In order ×3", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "InOrder");
            inOrderText.textWrappingMode = TextWrappingModes.NoWrap;
            var qtyW = OverlayParts.Width(inOrderText);
            var groupW = 132 + 24 + qtyW + 24 + 132;

            float orderY;
            float right = ox + rw;
            if (narrow)
            {
                meta.TopLeft(ox, y + 30, rw, 72);
                y += 132 + colGap;
                orderY = y;
                y += 132 + colGap;
                right = ox + Mathf.Max(addW, groupW);
            }
            else
            {
                orderY = y;
                meta.TopLeft(ox, y + 30, rw, 72);
                y += 132 + colGap;
            }
            addButton.Rect.TopLeft(narrow ? ox : right - addW, orderY, addW, 132);
            var gx = narrow ? ox : right - groupW;
            minusButton.Rect.TopLeft(gx, orderY, 132, 132);
            inOrderText.rectTransform.TopLeft(gx + 132 + 24, orderY + 36, qtyW, 60);
            plusButton.Rect.TopLeft(gx + 132 + 24 + qtyW + 24, orderY, 132, 132);

            y += BuildInfoAt(content, ox, y, rw, narrow, colGap);
            return y + 8;
        }

        float BuildInfoAt(RectTransform content, float ox, float top, float width, bool narrow, float gap)
        {
            var holder = Ui.Rect("InfoBlock", content);
            var h = BuildInfo(holder, width, narrow, gap);
            holder.TopLeft(ox, top, width, h);
            return h;
        }

        void RefreshOrder()
        {
            if (addButton == null || dish == null) return;
            var q = Host.Tray.QtyOf(dish);
            var focused = Focus.Current;
            var wasOrder = focused == addButton || focused == minusButton || focused == plusButton;
            addButton.gameObject.SetActive(q <= 0);
            minusButton.gameObject.SetActive(q > 0);
            plusButton.gameObject.SetActive(q > 0);
            inOrderText.gameObject.SetActive(q > 0);
            inOrderText.text = "In order ×" + q;
            plusButton.SetInteractable(q < OrderTray.MaxQty);
            if (plusButton.IconImage != null) plusButton.IconImage.color = q < OrderTray.MaxQty ? Palette.Ink : Palette.Disabled;
            if (!wasOrder) return;
            if (q <= 0) Focus.Set(addButton);
            else if (focused == addButton) Focus.Set(plusButton.Interactable ? plusButton : minusButton);
            else if (focused == plusButton && !plusButton.Interactable) Focus.Set(minusButton);
            else Focus.Set(focused);
        }

        /// <summary>Description and the Ingredients / Allergens / Diet chip rows. Returns the content height.</summary>
        float BuildInfo(RectTransform content, float width, bool narrow, float gap)
        {
            var y = 0f;
            var descSize = narrow ? 48f : 52f;
            var descLine = narrow ? 56f : 60f;
            var desc = Ui.Text(content, dish.Description, false, descSize, Palette.Ink, TextAlignmentOptions.TopLeft, descLine, "Description");
            var lines = OverlayParts.LineCount(desc, width);
            desc.rectTransform.TopLeft(0, y, width, lines * descLine);
            y += lines * descLine + gap;

            var chipH = narrow ? 64f : 72f;
            var chipGap = narrow ? 8f : 12f;

            var ingredients = new List<RectTransform>();
            foreach (var i in dish.Ingredients)
                ingredients.Add(OverlayParts.Chip(content, OverlayParts.Capitalise(i), null, 0, chipH));
            y += OverlayParts.ChipRow(content, "Ingredients", ingredients, width, y, chipH, chipGap, descSize) + gap;

            var allergens = new List<RectTransform>();
            foreach (var a in dish.Allergens)
            {
                var (icon, label) = OverlayParts.Allergen(a);
                allergens.Add(OverlayParts.Chip(content, label, icon, 1, chipH));
            }
            y += OverlayParts.ChipRow(content, "Allergens", allergens, width, y, chipH, chipGap, descSize) + gap;

            var diet = new List<RectTransform>();
            if (dish.Vegan) diet.Add(OverlayParts.Chip(content, "Vegan", "sprout", 1, chipH));
            else if (dish.Vegetarian) diet.Add(OverlayParts.Chip(content, "Vegetarian", "leaf", 1, chipH));
            if (dish.GlutenFree) diet.Add(OverlayParts.Chip(content, "Gluten-free", "nowheat", 1, chipH));
            if (dish.Spicy > 0) diet.Add(OverlayParts.Chip(content, "Spicy " + dish.Spicy + "/3", "chili", dish.Spicy, chipH, Palette.Red));
            y += OverlayParts.ChipRow(content, "Diet", diet, width, y, chipH, chipGap, descSize);
            return y + 8;
        }

        void RefreshSave(bool pop)
        {
            if (saveButton == null || dish == null) return;
            var saved = Host.Progress.IsSaved(dish.Id);
            saveButton.SetSkin(saved ? ButtonSkin.Normal : ButtonSkin.Primary);
            if (saveButton.Label != null) saveButton.Label.text = saved ? "Saved" : "Save dish";
            if (saveButton.IconImage != null)
            {
                saveButton.IconImage.sprite = Art.Icon(saved ? "heart" : "heart_outline");
                saveButton.IconImage.color = saved ? Palette.Red : Palette.Ink;
                // The ink outline belongs to the orange heart only.
                foreach (var o in saveButton.IconImage.GetComponents<Outline>()) o.enabled = saved;
                if (pop && !Host.Options.ReducedMotion)
                {
                    var icon = saveButton.IconImage.rectTransform;
                    Tween.Run(saveButton.IconImage, "pop", 0.12f, t =>
                    {
                        var s = 1f + 0.2f * Mathf.Sin(t * Mathf.PI);
                        icon.localScale = new Vector3(s, s, 1);
                    });
                }
            }
        }
    }

    /// <summary>Shared pieces of the menu, Tasting List, passport and map screens.</summary>
    internal static class OverlayParts
    {
        /// <summary>The panel's content box: inside the cloth border (24 left/top/right, 32 bottom), as the mockups position things.</summary>
        public static RectTransform Inner(RectTransform panel)
        {
            var r = Ui.Rect("Inner", panel);
            r.Fill(24, 24, 24, 32);
            return r;
        }

        /// <summary>Places the header flaps and the Close button where the mockups put them (8 outside the content box; Close at 24, 24).</summary>
        public static void AlignFrame(RectTransform header, UiButton close)
        {
            header.offsetMin = new Vector2(16, -16 - 176);
            header.offsetMax = new Vector2(-16, -16);
            header.SetAsLastSibling();
            if (close != null)
            {
                close.Rect.anchoredPosition = new Vector2(-48, -48);
                close.transform.SetAsLastSibling();
            }
        }

        public static void ClearNow(Transform t)
        {
            for (var i = t.childCount - 1; i >= 0; i--)
            {
                var c = t.GetChild(i).gameObject;
                c.SetActive(false);
                c.transform.SetParent(null, false);
                Object.Destroy(c);
            }
        }

        public static int LineCount(TMP_Text t, float width)
        {
            t.rectTransform.sizeDelta = new Vector2(width, 2000);
            t.textWrappingMode = TextWrappingModes.Normal;
            t.ForceMeshUpdate(true, true);
            return Mathf.Max(1, t.textInfo.lineCount);
        }

        public static float Width(TMP_Text t)
        {
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return Mathf.Ceil(t.GetPreferredValues(t.text, 4000, 200).x);
        }

        public static string Capitalise(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>The orange "SAMPLE" tag (height 72, orange-deep text) inside a layout row.</summary>
        public static RectTransform Tag(Transform parent)
        {
            var img = Ui.Sliced(parent, "buttons/tag_sample", "Sample");
            var t = Ui.Text(img.rectTransform, "SAMPLE", false, 48, Palette.OrangeDeep, TextAlignmentOptions.Center, 56);
            t.characterSpacing = 4;
            var w = Width(t) + 40;
            t.rectTransform.Fill();
            Ui.Size(img, w, 72);
            img.rectTransform.sizeDelta = new Vector2(w, 72);
            return img.rectTransform;
        }

        /// <summary>A chip: optional icons (repeated <paramref name="iconCount"/> times) and a label. Width fits the content.</summary>
        public static RectTransform Chip(Transform parent, string label, string icon, int iconCount, float height, Color? iconTint = null)
        {
            var img = Ui.Sliced(parent, "buttons/chip", "Chip");
            var rt = img.rectTransform;
            var x = 20f;
            if (icon != null)
            {
                for (var i = 0; i < iconCount; i++)
                {
                    var ic = Ui.Icon(rt, icon, iconTint ?? Palette.Ink);
                    if (iconTint.HasValue && iconTint.Value == Palette.Red) Ui.InkOutline(ic); // orange chili with its ink outline
                    ic.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(48, 48));
                    x += 48;
                }
                x += 8;
            }
            var t = Ui.Text(rt, label, false, 48, Palette.Ink, TextAlignmentOptions.Left, 56);
            var tw = Width(t);
            t.rectTransform.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(tw, height));
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.sizeDelta = new Vector2(x + tw + 20, height);
            return rt;
        }

        /// <summary>A labelled, wrapping row of chips (or "None listed"). Returns its height.</summary>
        public static float ChipRow(RectTransform parent, string label, List<RectTransform> chips, float width, float top,
            float chipH, float gap, float bodySize)
        {
            var lab = Ui.Text(parent, label, false, 48, Palette.Ink, TextAlignmentOptions.Left, 60, label);
            var lw = Width(lab);
            lab.rectTransform.TopLeft(0, top, lw, chipH);
            var x = lw + 8 + gap;
            var y = 0f;
            if (chips.Count == 0)
            {
                var none = Ui.Text(parent, "None listed", false, bodySize, Palette.Ink, TextAlignmentOptions.Left, 60, "None");
                none.rectTransform.TopLeft(x, top, Width(none), chipH);
                return chipH;
            }
            foreach (var c in chips)
            {
                var w = c.sizeDelta.x;
                if (x + w > width && x > lw + 8 + gap)
                {
                    x = 0;
                    y += chipH + gap;
                }
                c.TopLeft(x, top + y, w, chipH);
                x += w + gap;
            }
            return y + chipH;
        }

        /// <summary>Allergen → icon and label (GDD, Parts).</summary>
        public static (string icon, string label) Allergen(string a)
        {
            switch (a)
            {
                case "wheat/gluten": return ("wheat", "Gluten");
                case "egg": return ("egg", "Egg");
                case "milk": return ("milk", "Milk");
                case "peanut": return ("peanut", "Peanut");
                case "tree nuts": return ("nut", "Tree nuts");
                case "soy": return ("soy", "Soy");
                case "fish": return ("fish", "Fish");
                case "shellfish": return ("shrimp", "Shellfish");
                case "sesame": return ("sesame", "Sesame");
                default: return (null, Capitalise(a));
            }
        }

        /// <summary>A dashed 4-unit border drawn as solid segments (an unfound slot).</summary>
        public static void DashedBorder(RectTransform box, float size, Color c, float dash = 8, float gapLen = 8, float thick = 4)
        {
            for (var p = 0f; p < size; p += dash + gapLen)
            {
                var len = Mathf.Min(dash, size - p);
                Ui.Solid(box, c, "d").rectTransform.TopLeft(p, 0, len, thick);
                Ui.Solid(box, c, "d").rectTransform.TopLeft(p, size - thick, len, thick);
                Ui.Solid(box, c, "d").rectTransform.TopLeft(0, p, thick, len);
                Ui.Solid(box, c, "d").rectTransform.TopLeft(size - thick, p, thick, len);
            }
        }

        /// <summary>A solid square with a 4-unit (or given) border.</summary>
        public static Image BorderedBox(Transform parent, Color fill, Color border, float thick, string name)
        {
            var outer = Ui.Solid(parent, border, name);
            var innerImg = Ui.Solid(outer.rectTransform, fill, "Fill");
            innerImg.rectTransform.Fill(thick, thick, thick, thick);
            return outer;
        }
    }
}
