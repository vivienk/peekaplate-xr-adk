using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The AR Portal: the dish's 3D model turning on a holo pedestal in a window, with orbit, zoom, reset, previous/next,
    /// save and add to order. Opened over the dish detail; closing returns there.
    /// </summary>
    public sealed class ArPortalOverlay : Overlay
    {
        const float AutoTurn = 20f, Sensitivity = 0.4f, DragThreshold = 6f;

        DishRecord dish;
        RestaurantRecord restaurant;
        ArPortalStage stage;
        RectTransform inner, content, viewFrame, hintPlate, infoBottom;
        RawImage view;
        Image scanBar;
        TextMeshProUGUI titleText, subText, counterText;
        Image headerIcon;
        CanvasGroup hintGroup;
        UiButton prevButton, nextButton, zoomOut, zoomIn, resetButton, saveButton, addButton, minusButton, plusButton;
        readonly List<UiButton> infoButtons = new List<UiButton>();
        Vector2 viewPixels;

        // orbit state
        float yawFrom, yawTo, pitchFrom, pitchTo, zoomFrom, zoomTo, easeT = 1f, easeDur;
        float sinceDrag = 99f, hintFadeIn = -1f, lastTick = -1f, scanY;
        bool dragging, dragged;

        protected override void Build()
        {
            BuildFrame("indigo");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            var t = HeaderTitle(Art.Icon("portal"), 96, "AR Portal", "", Palette.Cream, 24, Palette.Cream);
            titleText = t.title;
            subText = t.sub;
            headerIcon = t.icon;
            subText.fontSize = 48;
            Ui.SetLineHeight(subText, 52);
            content = Ui.Rect("Content", inner).Fill();
            Header.SetAsLastSibling();
            CloseButton.transform.SetAsLastSibling();
            stage = ArPortalStage.Create(Host.Models, Art);
        }

        // ---------- public contract ----------

        /// <summary>Shows the dish (called before the host opens the portal over the detail).</summary>
        public void Show(DishRecord d)
        {
            if (d == null) return;
            dish = d;
            restaurant = d.Restaurant;
            ResetView(false);
            if (IsOpen) Rebuild();
        }

        // ---------- overlay ----------

        public override void OnOpen()
        {
            Host.Audio.PortalOpen = true;
            Host.Audio.Ui("sfx-portal-open");
            Host.Tray.Changed += OnTrayChanged;
            sinceDrag = 99f;
            hintFadeIn = -1f;
            dragging = false;
        }

        public override void OnClosed()
        {
            Host.Tray.Changed -= OnTrayChanged;
            Host.Audio.PortalOpen = false;
            Host.Audio.Ui("sfx-portal-close");
            stage.SetRendering(false, viewPixels);
            dragging = false;
        }

        public override void Relayout()
        {
            PanelHeight = Host.TouchMode ? 937 : 968;
            base.Relayout();
            Rebuild();
        }

        public override void PlayOpen()
        {
            base.PlayOpen();
            if (view == null) return;
            var rt = view.rectTransform;
            if (Host.Options.ReducedMotion)
            {
                rt.localScale = Vector3.one;
                Tween.Run(view, "ring", 0.15f, k => view.color = new Color(1, 1, 1, k));
                return;
            }
            Tween.Run(view, "ring", 0.35f, k =>
            {
                var e = Tween.EaseOut(k);
                rt.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, e);
                view.color = new Color(1, 1, 1, e);
            });
        }

        public override void Navigate(Vector2Int dir)
        {
            // Arrow keys turn the dish (read in Tick); WASD still moves the button focus.
            var k = Keyboard.current;
            if (k != null && (k.leftArrowKey.isPressed || k.rightArrowKey.isPressed || k.upArrowKey.isPressed || k.downArrowKey.isPressed)) return;
            base.Navigate(dir);
        }

        public override bool Back() => false;

        // ---------- layout ----------

        void Rebuild()
        {
            if (dish == null || content == null) return;
            var keep = Focus.Current != null ? Focus.Current.name : null;
            Focus.Clear();
            infoButtons.Clear();
            OverlayParts.ClearNow(content);

            var index = Host.Catalog.Restaurants.IndexOf(restaurant);
            var dye = Palette.DyeName(index);
            SetFlapSprites(dye);
            var onDye = Palette.OnDye(dye);
            titleText.color = subText.color = onDye;
            headerIcon.color = onDye;
            subText.text = restaurant.Name;

            var m = Host.Metrics;
            var narrow = m.Narrow;
            var touch = Host.TouchMode;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 56;
            var infoW = narrow ? 480f : 560f;
            var viewTop = 200f;
            // The key footer shows for keyboards only; touch and a headset's pointer get the room back.
            var keys = !touch && !Host.HeadsetPointer;
            var viewBottom = keys ? ih - 120 : ih - 40;
            var viewW = iw - 48 - infoW - 48 - 48;
            var viewH = viewBottom - viewTop;

            // View window: panel_holo around the RenderTexture.
            var frameImg = Ui.Sliced(content, "panels/panel_holo", "ViewFrame");
            viewFrame = frameImg.rectTransform;
            viewFrame.TopLeft(48, viewTop, viewW, viewH);
            var clip = Ui.Rect("Clip", viewFrame).Fill(12, 12, 12, 16);
            clip.gameObject.AddComponent<RectMask2D>();
            view = clip.gameObject.AddComponent<RawImage>();
            view.raycastTarget = true;
            var input = clip.gameObject.AddComponent<ArViewInput>();
            input.Orbit = OnDragOrbit;
            input.Pinch = OnPinch;
            input.Scroll = s => StepZoom(s > 0 ? 0.1f : -0.1f);
            input.Began = () => { dragging = true; dragged = false; };
            input.Ended = () => dragging = false;
            input.Threshold = DragThreshold;
            scanBar = Ui.Solid(clip, new Color(Palette.Cyan.r, Palette.Cyan.g, Palette.Cyan.b, 0.05f), "Scan");
            scanBar.rectTransform.anchorMin = new Vector2(0, 1);
            scanBar.rectTransform.anchorMax = new Vector2(1, 1);
            scanBar.rectTransform.pivot = new Vector2(0.5f, 1);
            scanBar.rectTransform.sizeDelta = new Vector2(0, 24);
            scanBar.gameObject.SetActive(!Host.Options.ReducedMotion);

            var k = UiScreen.Height / 1080f;
            viewPixels = new Vector2((viewW - 24) * k, (viewH - 28) * k);
            var loaded = stage.SetDish(dish, Art.PackageImage(dish.Image));
            stage.SetRendering(true, viewPixels);
            view.texture = stage.Texture;

            // Hint plate (top-left) and counter (top-right).
            var hint = Plate(viewFrame, "Hint");
            hintPlate = hint;
            var hr = Ui.Row(hint, 16, TextAnchor.MiddleCenter);
            hr.padding = new RectOffset(24, 24, 4, 12);
            Ui.Size(Ui.Icon(hint, "orbit", Palette.Ink), 48, 48);
            var hintText = Ui.Text(hint, touch ? "Drag to turn · Pinch to zoom" : Host.HeadsetPointer ? "Drag to turn the dish" : "Drag to turn · Wheel to zoom", false, 48, Palette.Ink,
                TextAlignmentOptions.Left, 56, "HintText");
            hintText.textWrappingMode = TextWrappingModes.NoWrap;
            var hintW = OverlayParts.Width(hintText) + 48 + 16 + 48;
            hint.TopLeft(24, 20, hintW, 96);
            hintGroup = Ui.GetOrAdd<CanvasGroup>(hint);
            hintGroup.alpha = hintFadeIn > -0.5f && hintFadeIn <= 0f ? 0f : 1f; // already faded this opening
            hintGroup.blocksRaycasts = false;

            var counter = Plate(viewFrame, "Counter");
            counterText = Ui.Text(counter, (dish.Index + 1) + "/" + restaurant.Dishes.Count, false, 48, Palette.Ink, TextAlignmentOptions.Center, 56);
            counterText.textWrappingMode = TextWrappingModes.NoWrap;
            counterText.rectTransform.Fill(0, 0, 0, 8);
            var cw = OverlayParts.Width(counterText) + 56;
            counter.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -20), new Vector2(cw, 96));
            // A narrow view wraps the hint onto two lines rather than running under the counter.
            var hintMax = viewW - cw - 64;
            if (hintW <= hintMax) hint.TopLeft(24, 20, hintW, 96);
            else
            {
                hintText.textWrappingMode = TextWrappingModes.Normal;
                var le = Ui.GetOrAdd<LayoutElement>(hintText);
                le.preferredWidth = hintMax - 48 - 16 - 48;
                hint.TopLeft(24, 20, hintMax, 136);
            }
            Ui.GetOrAdd<CanvasGroup>(counter).blocksRaycasts = false;

            prevButton = UiButton.Create(viewFrame, "Prev");
            prevButton.WithLabel(null, "chev_left");
            prevButton.Rect.At(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(132, 132));
            prevButton.OnClick = () => StepDish(-1);
            nextButton = UiButton.Create(viewFrame, "Next");
            nextButton.WithLabel(null, "chev_right");
            nextButton.Rect.At(new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-24, 0), new Vector2(132, 132));
            nextButton.OnClick = () => StepDish(1);

            // Zoom row, bottom-centre.
            zoomOut = UiButton.Create(viewFrame, "ZoomOut");
            zoomOut.WithLabel(null, "zoom_out");
            zoomOut.OnClick = () => StepZoom(-0.1f);
            resetButton = UiButton.Create(viewFrame, "Reset");
            resetButton.WithLabel("Reset view", "reset");
            resetButton.OnClick = () => ResetView(true);
            zoomIn = UiButton.Create(viewFrame, "ZoomIn");
            zoomIn.WithLabel(null, "zoom_in");
            zoomIn.OnClick = () => StepZoom(0.1f);
            var resetW = OverlayParts.Width(resetButton.Label) + 48 + 16 + 2 * 24 + 32;
            var rowW = 132 + 24 + resetW + 24 + 132;
            zoomOut.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-rowW / 2, 28), new Vector2(132, 132));
            resetButton.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(-rowW / 2 + 156, 28), new Vector2(resetW, 132));
            zoomIn.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(rowW / 2 - 132, 28), new Vector2(132, 132));

            // Info column.
            var x = iw - 48 - infoW;
            var name = Ui.Text(content, dish.Name, true, narrow ? 80 : 96, Palette.Ink, TextAlignmentOptions.TopLeft, narrow ? 76 : 88, "DishName");
            var lines = Mathf.Min(2, OverlayParts.LineCount(name, infoW));
            if (lines == 2 || narrow)
            {
                // A two-line name steps down to the narrow size so the allergen chips stay clear of the order buttons.
                name.fontSize = narrow ? 72 : 80;
                Ui.SetLineHeight(name, narrow ? 68 : 72);
                // Counted again at the smaller size: a name that now fits one line takes one line's height.
                lines = Mathf.Min(2, OverlayParts.LineCount(name, infoW));
            }
            var nameH = lines * (lines == 2 ? (narrow ? 68 : 72) : narrow ? 76 : 88) + 8;
            name.rectTransform.TopLeft(x, viewTop - 8, infoW, nameH);
            var y = viewTop - 8 + nameH + 16;

            var meta = Ui.Rect("Meta", content);
            var mx = 0f;
            if (dish.Sample)
            {
                var tag = OverlayParts.Tag(meta);
                tag.TopLeft(0, 0, tag.sizeDelta.x, 72);
                mx = tag.sizeDelta.x + 16;
            }
            var price = Ui.Text(meta, dish.Price ?? "", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Price");
            price.textWrappingMode = TextWrappingModes.NoWrap;
            price.rectTransform.TopLeft(mx, 6, infoW - mx, 60);
            meta.TopLeft(x, y, infoW, 72);
            y += 72 + 16;

            var chipH = narrow ? 64f : 72f;
            var chips = new List<RectTransform>();
            foreach (var a in dish.Allergens)
            {
                var (icon, label) = OverlayParts.Allergen(a);
                chips.Add(OverlayParts.Chip(content, label, icon, icon != null ? 1 : 0, chipH));
            }
            if (chips.Count == 0)
            {
                var none = Ui.Text(content, "None listed", false, 48, Palette.Ink, TextAlignmentOptions.Left, 60, "None");
                none.rectTransform.TopLeft(x, y, infoW, chipH);
            }
            else
            {
                // The chips shrink onto one row so they stay clear of the order buttons.
                var total = -12f;
                foreach (var c in chips) total += c.sizeDelta.x + 12;
                var fit = total > infoW ? Mathf.Max(0.6f, infoW / total) : 1f;
                // Keep the chips clear of the order buttons and their focus ring below (32 under the last row).
                var room = viewBottom - 132 - 16 - 132 - 32 - y;
                if (chipH * fit > room) fit = Mathf.Max(0.5f, room / chipH);
                var cx = 0f;
                foreach (var c in chips)
                {
                    var w = c.sizeDelta.x;
                    if (cx + w * fit > infoW && cx > 0) { cx = 0; y += chipH * fit + 12; }
                    c.TopLeft(x + cx, y, w, chipH);
                    c.localScale = new Vector3(fit, fit, 1);
                    cx += (w + 12) * fit;
                }
            }

            infoBottom = Ui.Rect("InfoBottom", content);
            infoBottom.TopLeft(x, viewBottom - 132 - 16 - 132, infoW, 132 + 16 + 132);
            BuildInfoButtons();

            if (keys) BuildFooter(ih, infoW);

            // Focus: Add to order (or the qty control) → Save → Reset view → Zoom out → Zoom in → Previous → Next → Close.
            RebuildFocus(keep);
        }

        RectTransform Plate(RectTransform parent, string name)
        {
            var img = Ui.Sliced(parent, "panels/panel_cloth", name);
            return img.rectTransform;
        }

        void BuildInfoButtons()
        {
            OverlayParts.ClearNow(infoBottom);
            addButton = minusButton = plusButton = null;
            var w = infoBottom.rect.width > 1 ? infoBottom.rect.width : infoBottom.sizeDelta.x;
            var qty = Host.Tray.QtyOf(dish);
            if (qty <= 0)
            {
                addButton = UiButton.Create(infoBottom, "AddToOrder", ButtonSkin.Primary);
                addButton.WithLabel("Add to order", "tray");
                addButton.Rect.TopLeft(0, 0, w, 132);
                addButton.OnClick = () => Host.AddToOrder(dish);
            }
            else
            {
                minusButton = UiButton.Create(infoBottom, "Minus");
                minusButton.WithLabel(null, "minus");
                minusButton.Rect.TopLeft(0, 0, 132, 132);
                minusButton.OnClick = () => Host.StepOrder(dish, -1);
                plusButton = UiButton.Create(infoBottom, "Plus");
                plusButton.WithLabel(null, "plus");
                plusButton.Rect.TopLeft(w - 132, 0, 132, 132);
                plusButton.OnClick = () => Host.StepOrder(dish, 1);
                plusButton.SetInteractable(qty < OrderTray.MaxQty);
                var t = Ui.Text(infoBottom, "In order ×" + qty, false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "InOrder");
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.rectTransform.TopLeft(132 + 24, 36, w - 2 * (132 + 24), 60);
            }

            var saved = Host.Progress.IsSaved(dish.Id);
            saveButton = UiButton.Create(infoBottom, "Save", saved ? ButtonSkin.Normal : ButtonSkin.Primary);
            saveButton.WithLabel(saved ? "Saved" : "Save dish", saved ? "heart" : "heart_outline", saved ? Palette.Red : Palette.Ink);
            if (saved) Ui.InkOutline(saveButton.IconImage);
            saveButton.Rect.TopLeft(0, 132 + 16, w, 132);
            saveButton.OnClick = () =>
            {
                Host.ToggleSave(dish);
                var keep = Focus.Current != null ? Focus.Current.name : null;
                BuildInfoButtons();
                RebuildFocus(keep);
                if (Host.Progress.IsSaved(dish.Id) && !Host.Options.ReducedMotion && saveButton.IconImage != null)
                {
                    var icon = saveButton.IconImage.rectTransform;
                    Tween.Run(icon, "pop", 0.12f, k => icon.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(k * Mathf.PI)));
                }
            };
        }

        void BuildFooter(float ih, float infoW)
        {
            var footer = Ui.Rect("Footer", content);
            footer.TopLeft(48, ih - 104, Host.Metrics.PanelWidth(PanelCap) - 48 - 96, 80);
            Ui.Row(footer, 32, TextAnchor.MiddleLeft);
            FooterGroup(footer, "Turn", r => { Ui.ArrowCap(r, 180); Ui.ArrowCap(r, 0); });
            FooterGroup(footer, "Tilt", r => { Ui.ArrowCap(r, 90); Ui.ArrowCap(r, 270); });
            FooterGroup(footer, "Zoom", r => { Ui.KeyCap(r, "+"); Ui.KeyCap(r, "−"); });
            FooterGroup(footer, "Reset", r => Ui.KeyCap(r, "R"));
            if (!Host.Metrics.Narrow) FooterGroup(footer, "Back", r => Ui.KeyCap(r, "Esc")); // narrow: Esc and Close already say it
        }

        static void FooterGroup(RectTransform parent, string label, System.Action<RectTransform> caps)
        {
            var span = Ui.Rect("Hint " + label, parent);
            Ui.Row(span, 12, TextAnchor.MiddleLeft);
            caps(span);
            var t = Ui.Text(span, label, false, 48, Palette.InkSoft, TextAlignmentOptions.Left, 60);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        void RebuildFocus(string keep)
        {
            Focus.Clear();
            UiButton first = null;
            if (addButton != null) { Focus.Add(addButton); first = addButton; }
            if (minusButton != null) Focus.Add(minusButton);
            if (plusButton != null)
            {
                Focus.Add(plusButton);
                first = plusButton.Interactable ? plusButton : minusButton;
            }
            Focus.Add(saveButton);
            Focus.Add(resetButton);
            Focus.Add(zoomOut);
            Focus.Add(zoomIn);
            Focus.Add(prevButton);
            Focus.Add(nextButton);
            Focus.Add(CloseButton);
            UiButton target = null;
            if (keep != null)
                foreach (var b in Focus.Items)
                    if (b != null && b.name == keep && b.Interactable) { target = b; break; }
            if (target == null && (keep == "AddToOrder" || keep == "Minus" || keep == "Plus")) target = first;
            Focus.ShowRing = !Host.TouchMode;
            Focus.Set(target ?? first);
        }

        void OnTrayChanged()
        {
            if (!IsOpen || dish == null) return;
            var keep = Focus.Current != null ? Focus.Current.name : null;
            BuildInfoButtons();
            RebuildFocus(keep);
        }

        // ---------- dish and view ----------

        void StepDish(int delta)
        {
            var n = restaurant.Dishes.Count;
            var next = restaurant.Dishes[((dish.Index + delta) % n + n) % n];
            Host.Audio.Ui("sfx-ui-move");
            dish = next;
            ResetView(false);
            var keep = Focus.Current != null ? Focus.Current.name : null;
            Rebuild();
            RebuildFocus(keep);
        }

        void ResetView(bool animate)
        {
            if (!animate)
            {
                stage.Yaw = yawTo = ArPortalStage.YawDefault;
                stage.Pitch = pitchTo = ArPortalStage.PitchDefault;
                stage.Zoom = zoomTo = 1f;
                easeT = 1f;
                return;
            }
            EaseTo(ArPortalStage.YawDefault + Mathf.Round((stage.Yaw - ArPortalStage.YawDefault) / 360f) * 360f, ArPortalStage.PitchDefault, 1f, 0.3f);
            Tick80("sfx-orbit-tick");
        }

        void EaseTo(float yaw, float pitch, float zoom, float seconds)
        {
            yawFrom = stage.Yaw;
            pitchFrom = stage.Pitch;
            zoomFrom = stage.Zoom;
            yawTo = yaw;
            pitchTo = pitch;
            zoomTo = zoom;
            easeT = 0f;
            easeDur = seconds;
        }

        void StepZoom(float delta)
        {
            var target = Mathf.Round(((easeT < 1f ? zoomTo : stage.Zoom) + delta) * 10f) / 10f;
            var clamped = Mathf.Clamp(target, ArPortalStage.ZoomMin, ArPortalStage.ZoomMax);
            if (Mathf.Approximately(clamped, ArPortalStage.ZoomMin) || Mathf.Approximately(clamped, ArPortalStage.ZoomMax)) Tick80("sfx-orbit-tick");
            EaseTo(easeT < 1f ? yawTo : stage.Yaw, easeT < 1f ? pitchTo : stage.Pitch, clamped, 0.15f);
        }

        void KeyOrbit(float dYaw, float dPitch)
        {
            var baseYaw = easeT < 1f ? yawTo : stage.Yaw;
            var basePitch = easeT < 1f ? pitchTo : stage.Pitch;
            var p = Mathf.Clamp(basePitch + dPitch, ArPortalStage.PitchMin, ArPortalStage.PitchMax);
            EaseTo(baseYaw + dYaw, p, easeT < 1f ? zoomTo : stage.Zoom, 0.25f);
            sinceDrag = 0f;
            Tick80("sfx-orbit-tick");
        }

        void OnDragOrbit(Vector2 deltaPx)
        {
            // 0.4° per (CSS) pixel dragged.
            easeT = 1f;
            stage.Yaw += deltaPx.x * Sensitivity;
            var p = stage.Pitch - deltaPx.y * Sensitivity;
            var clamped = Mathf.Clamp(p, ArPortalStage.PitchMin, ArPortalStage.PitchMax);
            if (!Mathf.Approximately(clamped, p) && !Mathf.Approximately(stage.Pitch, clamped)) Tick80("sfx-orbit-tick");
            stage.Pitch = clamped;
            sinceDrag = 0f;
            if (!dragged)
            {
                dragged = true;
                if (hintFadeIn < 0) hintFadeIn = 4f;
            }
        }

        void OnPinch(float ratio)
        {
            easeT = 1f;
            var z = stage.Zoom / Mathf.Max(0.01f, ratio);
            var clamped = Mathf.Clamp(z, ArPortalStage.ZoomMin, ArPortalStage.ZoomMax);
            if (!Mathf.Approximately(clamped, z) && !Mathf.Approximately(stage.Zoom, clamped)) Tick80("sfx-orbit-tick");
            stage.Zoom = clamped;
            sinceDrag = 0f;
        }

        void Tick80(string id)
        {
            if (Time.unscaledTime - lastTick < 0.08f) return;
            lastTick = Time.unscaledTime;
            Host.Audio.Ui(id);
        }

        public override void Tick(float dt)
        {
            if (dish == null) return;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.leftArrowKey.wasPressedThisFrame) KeyOrbit(-45f, 0);
                if (k.rightArrowKey.wasPressedThisFrame) KeyOrbit(45f, 0);
                if (k.upArrowKey.wasPressedThisFrame) KeyOrbit(0, 10f);
                if (k.downArrowKey.wasPressedThisFrame) KeyOrbit(0, -10f);
                if (k.equalsKey.wasPressedThisFrame || k.numpadPlusKey.wasPressedThisFrame) StepZoom(0.1f);
                if (k.minusKey.wasPressedThisFrame || k.numpadMinusKey.wasPressedThisFrame) StepZoom(-0.1f);
                if (k.rKey.wasPressedThisFrame) ResetView(true);
            }

            if (easeT < 1f)
            {
                easeT = Mathf.Min(1f, easeT + dt / Mathf.Max(0.01f, easeDur));
                var e = Tween.EaseOut(easeT);
                stage.Yaw = Mathf.Lerp(yawFrom, yawTo, e);
                stage.Pitch = Mathf.Lerp(pitchFrom, pitchTo, e);
                stage.Zoom = Mathf.Lerp(zoomFrom, zoomTo, e);
            }
            else if (!dragging && !Host.Options.ReducedMotion)
            {
                sinceDrag += dt;
                if (sinceDrag >= 3f) stage.Yaw += AutoTurn * dt;
            }
            if (dragging) sinceDrag = 0f;
            stage.Yaw = Mathf.Repeat(stage.Yaw + 180f, 360f * 64f) - 180f;

            // The hint leaves 4 s after the first drag.
            if (hintFadeIn > 0)
            {
                hintFadeIn -= dt;
                if (hintFadeIn <= 0 && hintGroup != null)
                {
                    var g = hintGroup;
                    Tween.Run(g, "fade", 0.3f, t => g.alpha = 1 - t);
                }
            }

            if (scanBar != null && scanBar.gameObject.activeSelf)
            {
                var h = ((RectTransform)scanBar.transform.parent).rect.height;
                scanY = (scanY + dt * 90f) % Mathf.Max(1f, h + 24);
                scanBar.rectTransform.anchoredPosition = new Vector2(0, -scanY);
            }
        }
    }

    /// <summary>
    /// Drag (one pointer) orbits, two pointers pinch, the wheel zooms. Drags are measured in CSS-like pixels: screen pixels
    /// for the mouse, and a 360-px-tall basis for touch (a canvas unit is a third of a CSS px on such a phone).
    /// </summary>
    public sealed class ArViewInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        public System.Action<Vector2> Orbit;
        public System.Action<float> Pinch;
        public System.Action<float> Scroll;
        public System.Action Began, Ended;
        public float Threshold = 6f;

        readonly Dictionary<int, Vector2> pointers = new Dictionary<int, Vector2>();
        readonly Dictionary<int, Vector2> pressAt = new Dictionary<int, Vector2>();
        bool orbiting;

        static float Units => 1080f / Mathf.Max(1, UiScreen.Height);

        static float PxScale(PointerEventData e) =>
            e is UnityEngine.InputSystem.UI.ExtendedPointerEventData x && x.pointerType == UnityEngine.InputSystem.UI.UIPointerType.Touch ? Units / 3f : 1f;

        public void OnPointerDown(PointerEventData e)
        {
            pointers[e.pointerId] = e.position;
            pressAt[e.pointerId] = e.position;
            if (pointers.Count == 1) { orbiting = false; Began?.Invoke(); }
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnDrag(PointerEventData e)
        {
            if (!pointers.ContainsKey(e.pointerId)) return;
            var prev = pointers[e.pointerId];
            if (pointers.Count >= 2)
            {
                var other = Vector2.zero;
                foreach (var kv in pointers) if (kv.Key != e.pointerId) { other = kv.Value; break; }
                var before = Vector2.Distance(prev, other);
                var after = Vector2.Distance(e.position, other);
                pointers[e.pointerId] = e.position;
                if (before > 1f) Pinch?.Invoke(after / before);
                return;
            }
            pointers[e.pointerId] = e.position;
            if (!orbiting)
            {
                if ((e.position - pressAt[e.pointerId]).magnitude * PxScale(e) < Threshold) return;
                orbiting = true;
            }
            Orbit?.Invoke((e.position - prev) * PxScale(e));
        }

        public void OnPointerUp(PointerEventData e)
        {
            pointers.Remove(e.pointerId);
            pressAt.Remove(e.pointerId);
            if (pointers.Count == 0) { orbiting = false; Ended?.Invoke(); }
        }

        public void OnScroll(PointerEventData e)
        {
            if (Mathf.Abs(e.scrollDelta.y) > 0.01f) Scroll?.Invoke(e.scrollDelta.y);
        }

        void OnApplicationFocus(bool has)
        {
            if (has) return;
            // A lost focus ends the drag.
            pointers.Clear();
            pressAt.Clear();
            if (orbiting) Ended?.Invoke();
            orbiting = false;
        }

        void OnDisable()
        {
            pointers.Clear();
            pressAt.Clear();
            orbiting = false;
        }
    }
}
