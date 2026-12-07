using System;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// A full-screen modal screen. Most hang from a wood rail as a noren panel (<see cref="BuildFrame"/>).
    /// The host opens, closes and routes input to the top overlay.
    /// </summary>
    public abstract class Overlay : MonoBehaviour
    {
        protected IMarketHost Host;
        protected MarketArt Art;
        public RectTransform Root { get; private set; }
        public readonly FocusGroup Focus = new FocusGroup();
        public bool IsOpen { get; set; }

        // Frame parts (null when the overlay builds its own look).
        protected Image Scrim;
        protected RectTransform Hang;
        protected RectTransform Rail;
        protected RectTransform Panel;
        protected RectTransform Header;
        protected RectTransform HeaderMain;
        protected Image[] Flaps;
        protected UiButton CloseButton;
        protected CanvasGroup Group;
        protected float PanelCap = 1680;
        protected float PanelHeight = 968;

        public void Setup(IMarketHost host, RectTransform root)
        {
            Host = host;
            Art = host.Art;
            Root = root;
            Group = root.gameObject.AddComponent<CanvasGroup>();
            Build();
            root.gameObject.SetActive(false);
        }

        protected abstract void Build();

        /// <summary>Refreshes content from the session and sets the default focus.</summary>
        public virtual void OnOpen() { }

        public virtual void OnClosed() { }

        /// <summary>Re-applies sizes after the screen changes (also called right after OnOpen).</summary>
        public virtual void Relayout()
        {
            if (Hang == null) return;
            var m = Host.Metrics;
            var w = m.PanelWidth(PanelCap);
            Hang.anchorMin = Hang.anchorMax = new Vector2(0, 1);
            Hang.pivot = new Vector2(0.5f, 1);
            Hang.anchoredPosition = new Vector2(m.SafeCenterX, -40);
            Hang.sizeDelta = new Vector2(w, PanelHeight + 16);
        }

        public virtual void Navigate(Vector2Int dir)
        {
            if (Focus.Move(dir)) Host.Audio.Ui("sfx-ui-move");
        }

        public virtual void Submit() => Focus.Submit();

        /// <summary>Esc/Backspace. Return true when handled inside (e.g. detail → list); false lets the host close this overlay.</summary>
        public virtual bool Back() => false;

        public virtual void Tick(float dt) { }

        /// <summary>The scrim's Image alpha (Linear-corrected values from the GDD's Unity notes).</summary>
        protected virtual float ScrimAlpha => 0.94f;

        // ---------- frame ----------

        /// <summary>
        /// Builds scrim + rail + cloth panel + a three-flap header (widths 6:1:1 unless given) and a Close button.
        /// Returns the panel; content goes inside it in mockup coordinates (top-left origin).
        /// </summary>
        protected RectTransform BuildFrame(string dye, float[] flapWeights = null, bool closeButton = true)
        {
            Scrim = Ui.Solid(Root, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, ScrimAlpha), "Scrim");
            Scrim.rectTransform.Fill();
            Scrim.raycastTarget = true; // taps outside the panel do nothing

            Hang = Ui.Rect("Hang", Root);
            Panel = Ui.Sliced(Hang, "panels/panel_cloth", "Panel").rectTransform;
            Panel.anchorMin = new Vector2(0, 0);
            Panel.anchorMax = new Vector2(1, 1);
            Panel.pivot = new Vector2(0.5f, 1);
            Panel.offsetMin = Vector2.zero;
            Panel.offsetMax = new Vector2(0, -16);
            Panel.GetComponent<Image>().raycastTarget = true;

            Header = Ui.Rect("Header", Panel);
            Header.anchorMin = new Vector2(0, 1);
            Header.anchorMax = new Vector2(1, 1);
            Header.pivot = new Vector2(0.5f, 1);
            // The mockup places the header 8 outside the cloth's 24-unit border, i.e. 16 inside the panel's edge.
            Header.offsetMin = new Vector2(16, -16 - 176);
            Header.offsetMax = new Vector2(-16, -16);
            var row = Ui.Row(Header, 8, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            flapWeights = flapWeights ?? new float[] { 6, 1, 1 };
            Flaps = new Image[flapWeights.Length];
            for (var i = 0; i < flapWeights.Length; i++)
            {
                Flaps[i] = Ui.Sliced(Header, "panels/flap_" + dye, "Flap" + i);
                var le = Flaps[i].gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = flapWeights[i];
                le.minWidth = 0;
                le.preferredWidth = 48; // the flap's fixed side borders; the main flap's padding is added below

            }
            var mainIndex = 0;
            for (var i = 1; i < flapWeights.Length; i++) if (flapWeights[i] > flapWeights[mainIndex]) mainIndex = i;
            HeaderMain = Flaps[mainIndex].rectTransform;
            Flaps[mainIndex].GetComponent<LayoutElement>().preferredWidth = 96;

            Rail = Ui.Sliced(Hang, "panels/rail_wood", "Rail").rectTransform;
            Rail.anchorMin = new Vector2(0, 1);
            Rail.anchorMax = new Vector2(1, 1);
            Rail.pivot = new Vector2(0.5f, 1);
            Rail.offsetMin = new Vector2(-40, -32);
            Rail.offsetMax = new Vector2(40, 0);

            if (closeButton)
            {
                CloseButton = UiButton.Create(Panel, "Close");
                CloseButton.Rect.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -48), new Vector2(132, 132));
                CloseButton.WithLabel(null, "close");
                CloseButton.OnClick = () => Host.CloseTop();
            }
            return Panel;
        }

        /// <summary>Header title block: optional emblem/icon, H1 title and optional subtitle, inside the main flap.</summary>
        protected (TextMeshProUGUI title, TextMeshProUGUI sub, Image icon) HeaderTitle(Sprite icon, float iconSize, string title, string sub,
            Color textColor, float left = 24, Color? iconTint = null)
        {
            var box = Ui.Rect("Title", HeaderMain);
            box.Fill(left, 16, 24, 32);
            var row = Ui.Row(box, 24, TextAnchor.MiddleLeft);
            Image img = null;
            if (icon != null)
            {
                img = Ui.Image(box, icon, "HeaderIcon");
                if (iconTint.HasValue) img.color = iconTint.Value;
                Ui.Size(img, iconSize, iconSize);
            }
            var col = Ui.Rect("Lines", box);
            var v = col.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlHeight = v.childControlWidth = true;
            v.childForceExpandHeight = v.childForceExpandWidth = false;
            v.spacing = 0;
            v.childAlignment = TextAnchor.MiddleLeft;
            var t = Ui.Text(col, title, true, 96, textColor, TextAlignmentOptions.Left, 88, "H1");
            t.textWrappingMode = TextWrappingModes.NoWrap;
            TextMeshProUGUI s = null;
            if (sub != null)
            {
                s = Ui.Text(col, sub, false, 48, textColor, TextAlignmentOptions.Left, 52, "Sub");
                s.textWrappingMode = TextWrappingModes.NoWrap;
            }
            return (t, s, img);
        }

        public void SetFlapSprites(string dye)
        {
            if (Flaps == null) return;
            foreach (var f in Flaps) f.sprite = Art.Ui("panels/flap_" + dye);
        }

        // ---------- motion ----------

        public virtual void PlayOpen()
        {
            var reduced = Host.Options.ReducedMotion;
            if (Hang == null || reduced)
            {
                Tween.Run(this, "open", reduced ? 0.12f : 0.16f, t => Group.alpha = t);
                if (Hang != null) Hang.localScale = Vector3.one;
                return;
            }
            Group.alpha = 1;
            var basePos = Hang.anchoredPosition;
            Tween.Run(this, "scrim", 0.12f, t => { if (Scrim) Scrim.canvasRenderer.SetAlpha(t); });
            Tween.Run(this, "open", 0.18f, t =>
            {
                var e = Tween.EaseOut(t);
                Hang.anchoredPosition = basePos + new Vector2(0, 48 * (1 - e));
                Panel.localScale = new Vector3(1, Mathf.Lerp(0.9f, 1f, e), 1);
                SetPanelAlpha(e);
            });
            if (Flaps != null)
                Tween.Run(Header, "sway", 0.4f, t =>
                {
                    var a = Mathf.Sin(t * Mathf.PI * 2f) * (1 - t);
                    for (var i = 0; i < Flaps.Length; i++)
                        Flaps[i].rectTransform.localEulerAngles = new Vector3(0, 0, a * (i % 2 == 0 ? 1f : -1f));
                }, () => { foreach (var f in Flaps) f.rectTransform.localEulerAngles = Vector3.zero; });
        }

        public virtual void PlayClose(Action done)
        {
            var dur = Host.Options.ReducedMotion ? 0.12f : 0.14f;
            Tween.Run(this, "open", dur, t => Group.alpha = 1 - t, done);
        }

        void SetPanelAlpha(float a)
        {
            var g = Ui.GetOrAdd<CanvasGroup>(Panel);
            g.alpha = a;
            var rg = Ui.GetOrAdd<CanvasGroup>(Rail);
            rg.alpha = Mathf.Max(a, 0.5f);
        }

        // ---------- scrolling ----------

        /// <summary>A vertical scroll region (RectMask2D) with the cloth-shade track and wood thumb. Content grows downward.</summary>
        protected ScrollRect ScrollRegion(RectTransform parent, string name, out RectTransform content, out RectTransform barTrack)
        {
            var view = Ui.Rect(name, parent);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 60;
            sr.inertia = false;
            content = Ui.Rect("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            sr.viewport = view;
            sr.content = content;

            barTrack = Ui.Solid(parent, Palette.Ink, name + "Bar").rectTransform;
            var inner = Ui.Solid(barTrack, Palette.CreamShade, "Track");
            inner.rectTransform.Fill(4, 4, 4, 4);
            var area = Ui.Rect("Area", barTrack).Fill(4, 4, 4, 4);
            var thumb = Ui.Solid(area, Palette.Wood, "Thumb");
            var bar = barTrack.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            thumb.rectTransform.Fill();
            sr.verticalScrollbar = bar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return sr;
        }

        /// <summary>Scrolls so the child is fully visible, with a margin for focus rings.</summary>
        protected static void ScrollIntoView(ScrollRect sr, RectTransform child, float margin = 40)
        {
            if (sr == null || child == null) return;
            Canvas.ForceUpdateCanvases();
            var view = sr.viewport;
            var content = sr.content;
            var viewH = view.rect.height;
            var contentH = content.rect.height;
            if (contentH <= viewH) return;
            var corners = new Vector3[4];
            child.GetWorldCorners(corners);
            var top = content.InverseTransformPoint(corners[1]).y;
            var bottom = content.InverseTransformPoint(corners[0]).y;
            var scroll = content.anchoredPosition.y; // distance scrolled down
            var childTop = -top;     // distance from content top
            var childBottom = -bottom;
            if (childTop - margin < scroll) scroll = childTop - margin;
            else if (childBottom + margin > scroll + viewH) scroll = childBottom + margin - viewH;
            scroll = Mathf.Clamp(scroll, 0, contentH - viewH);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, scroll);
        }
    }
}
