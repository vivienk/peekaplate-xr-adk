using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// Explore HUD: pause button, the current district's minimap with restaurant pins and its name, the passport counter
    /// (stamps n/7 and finds n/28), the Tasting List button and the Order Tray button (hidden while the tray is empty).
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, minimap, mapArea, pinLayer;
        UiButton pause, passport, tasting, tray, mapButton;
        TextMeshProUGUI findsText, districtText;
        RawImage mapImage;
        RectTransform me;
        float tileUnits = 8f;
        readonly List<(RectTransform pin, GameObject ok, string id)> pins = new List<(RectTransform, GameObject, string)>();
        public System.Action PauseClicked, MapClicked, PassportClicked, TastingClicked, TrayClicked;
        int shownStamps = -1, shownTasting = -1, shownFinds = -1, shownTray = -1;

        public void Build(IMarketHost h, RectTransform r)
        {
            host = h;
            root = r;
            pause = UiButton.Create(root, "Pause");
            pause.WithLabel(null, "pause");
            pause.OnClick = () => PauseClicked?.Invoke();
            pause.Focusable = false;

            mapButton = UiButton.Create(root, "Minimap", ButtonSkin.Plain);
            mapButton.Focusable = false;
            mapButton.OnClick = () => MapClicked?.Invoke();
            minimap = mapButton.Rect;
            var well = Ui.Solid(minimap, Palette.Night, "Well");
            well.rectTransform.TopLeft(24, 24, 352, 256);
            mapArea = Ui.Rect("Map", minimap);
            mapImage = mapArea.gameObject.AddComponent<RawImage>();
            mapImage.raycastTarget = false;
            pinLayer = Ui.Rect("Pins", mapArea).Fill();
            me = Ui.Solid(mapArea, Palette.Ink, "You").rectTransform;
            me.sizeDelta = new Vector2(20, 20);
            me.anchorMin = me.anchorMax = Vector2.zero;
            Ui.Solid(me, Palette.Yellow, "Fill").rectTransform.Fill(4, 4, 4, 4);
            districtText = Ui.Text(minimap, "", false, 48, Palette.Cream, TextAlignmentOptions.Left, 52, "District");
            Ui.Outline(districtText);
            districtText.textWrappingMode = TextWrappingModes.NoWrap;
            districtText.rectTransform.TopLeft(40, 220, 320, 56);
            var frame = Ui.Sliced(minimap, "minimap/minimap_frame", "Frame");
            frame.rectTransform.Fill();

            passport = UiButton.Create(root, "Passport");
            passport.WithLabel("0/7", "passport", null, 48);
            var spacer = Ui.Rect("Gap", passport.Content);
            Ui.Size(spacer, 0, 1);
            var charm = Ui.Icon(passport.Content, "charm", Palette.Ink);
            Ui.Size(charm, 48, 48);
            findsText = Ui.Text(passport.Content, "0/28", false, 48, Palette.Ink, TextAlignmentOptions.Center, 60, "Finds");
            findsText.textWrappingMode = TextWrappingModes.NoWrap;
            passport.OnClick = () => PassportClicked?.Invoke();
            passport.Focusable = false;
            tasting = UiButton.Create(root, "TastingList");
            tasting.WithLabel("0", "heart", Palette.Red, 48);
            Ui.InkOutline(tasting.IconImage);
            tasting.OnClick = () => TastingClicked?.Invoke();
            tasting.Focusable = false;
            tray = UiButton.Create(root, "OrderTray");
            tray.WithLabel("0", "tray", null, 48);
            tray.OnClick = () => TrayClicked?.Invoke();
            tray.Focusable = false;
            SetDistrict();
            Relayout();
        }

        public RectTransform Minimap => minimap;

        /// <summary>Rebuilds the minimap for the district the player is in.</summary>
        public void SetDistrict()
        {
            var layout = host.Layout;
            tileUnits = layout.Width >= 44 ? 8f : 8.8f;
            var mw = layout.Width * tileUnits;
            var mh = layout.Height * tileUnits;
            mapArea.TopLeft(24 + (352 - mw) * 0.5f, 24 + (256 - mh) * 0.5f, mw, mh);
            mapImage.texture = host.MapTexture;
            districtText.text = host.DistrictName;
            Ui.Clear(pinLayer);
            pins.Clear();
            foreach (var rec in host.Catalog.Restaurants)
            {
                var obj = layout.Find(rec.Id);
                if (obj == null || rec.District != layout.District) continue;
                var pin = Ui.Solid(pinLayer, Palette.Cream, "Pin " + rec.Id).rectTransform;
                pin.sizeDelta = new Vector2(72, 72);
                var inner = Ui.Solid(pin, Palette.Navy, "Fill");
                inner.rectTransform.Fill(4, 4, 4, 4);
                var em = Ui.Image(pin, host.Art.PackageImage(rec.Emblem), "Emblem");
                em.rectTransform.Fill(4, 4, 4, 4);
                var ok = Ui.Solid(pin, Palette.Ink, "Visited").rectTransform;
                ok.At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(16, -16), new Vector2(40, 40));
                Ui.Solid(ok, Palette.Cream, "Tile").rectTransform.Fill(4, 4, 4, 4);
                var chk = Ui.Icon(ok, "check", Palette.FoundGreen, 24);
                chk.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24, 24));
                var p = obj.Pivot;
                pin.anchorMin = pin.anchorMax = Vector2.zero;
                pin.pivot = new Vector2(0.5f, 0.5f);
                pin.anchoredPosition = new Vector2(p.x * tileUnits, (p.y + 1.5f) * tileUnits);
                pins.Add((pin, ok.gameObject, rec.Id));
            }
            me.SetAsLastSibling();
        }

        public void Relayout()
        {
            var m = host.Metrics;
            pause.Rect.TopLeft(m.SafeL, m.SafeT, 132, 132);
            minimap.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-m.SafeR, -m.SafeT), new Vector2(400, 308));
            var pw = Mathf.Ceil(passport.Label.GetPreferredValues("7/7").x + findsText.GetPreferredValues("28/28").x + 48 * 2 + 16 * 3 + 2 * 28 + 32);
            passport.Rect.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-m.SafeR, -(m.SafeT + 324)), new Vector2(Mathf.Max(380, pw), 132));
            PlaceButtons();
        }

        void PlaceButtons()
        {
            var m = host.Metrics;
            var hasTray = host.Tray.Count > 0;
            Ui.SetActive(tray, hasTray);
            tray.Rect.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-m.SafeR, -(m.SafeT + 480)), new Vector2(180, 132));
            tasting.Rect.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(-(m.SafeR + (hasTray ? 204 : 0)), -(m.SafeT + 480)), new Vector2(180, 132));
        }

        /// <summary>The tray count bumps (scale 1.2 → 1 over 0.15 s) when a line changes.</summary>
        public void BumpTray()
        {
            if (host.Options.ReducedMotion || tray == null) return;
            Tween.Run(tray, "bump", 0.15f, t => tray.Body.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.2f, 1f, t));
        }

        /// <summary>The left edge of the minimap in canvas units (for the toast width rule).</summary>
        public float MinimapLeft => host.Metrics.W - host.Metrics.SafeR - 400;

        public void Tick()
        {
            var p = host.PlayerPosition;
            me.anchoredPosition = new Vector2(Mathf.Round(p.x * tileUnits), Mathf.Round(p.y * tileUnits));
            var progress = host.Progress;
            // Counter strings are rebuilt only when a count changes (no per-frame allocation).
            if (progress.Stamps.Count != shownStamps)
            {
                shownStamps = progress.Stamps.Count;
                passport.Label.text = shownStamps + "/" + host.Catalog.Restaurants.Count;
            }
            if (progress.Finds.Count != shownFinds)
            {
                shownFinds = progress.Finds.Count;
                findsText.text = shownFinds + "/" + MarketProgress.FindTotal;
            }
            if (progress.Tasting.Count != shownTasting)
            {
                shownTasting = progress.Tasting.Count;
                tasting.Label.text = shownTasting.ToString();
            }
            if (host.Tray.Count != shownTray)
            {
                shownTray = host.Tray.Count;
                tray.Label.text = shownTray.ToString();
                PlaceButtons();
            }
            foreach (var (pin, ok, id) in pins) if (ok.activeSelf != progress.HasStamp(id)) ok.SetActive(progress.HasStamp(id));
        }
    }

    /// <summary>Top-centre toasts: slide down and fade in, hold 2.5 s, fade out; two at most, a third waits.</summary>
    public sealed class ToastStack : MonoBehaviour
    {
        sealed class Item
        {
            public RectTransform Rt;
            public CanvasGroup Group;
            public float Age;
            public float Hold = 2.5f;
            public bool Leaving;
        }

        IMarketHost host;
        RectTransform root;
        readonly List<Item> live = new List<Item>();
        readonly Queue<(string text, Sprite icon, Color tint, bool stamp)> queue = new Queue<(string, Sprite, Color, bool)>();
        public float MaxWidth = 880;
        public float Bottom { get; private set; }
        /// <summary>While an overlay is open, slips print at the bottom centre so they never cover its header.</summary>
        public bool AtBottom;

        public void Build(IMarketHost h, RectTransform r)
        {
            host = h;
            root = r;
        }

        public void Show(string text, Sprite icon, Color tint, bool stamp = false)
        {
            queue.Enqueue((text, icon, tint, stamp));
            // A newcomer pushes the oldest out early (after at least 0.8 s).
            if (live.Count >= 2)
            {
                var oldest = live[0];
                if (!oldest.Leaving) oldest.Hold = Mathf.Max(0.8f, oldest.Age);
            }
        }

        public void ClearAll()
        {
            foreach (var i in live) Destroy(i.Rt.gameObject);
            live.Clear();
            queue.Clear();
        }

        void Spawn((string text, Sprite icon, Color tint, bool stamp) t)
        {
            var panel = Ui.Sliced(root, "panels/panel_cloth", "Toast");
            var rt = panel.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
            rt.pivot = new Vector2(0.5f, 1);
            var row = Ui.Row(rt, 16, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(32, 32, 20, 28);
            var iconSize = t.stamp ? 64 : 48;
            var icon = Ui.Image(rt, t.icon, "Icon");
            icon.color = t.tint;
            Ui.Size(icon, iconSize, iconSize);
            var label = Ui.Text(rt, t.text, false, 48, Palette.Ink, TextAlignmentOptions.Left, 56);
            label.textWrappingMode = TextWrappingModes.Normal;
            var textMax = MaxWidth - 64 - iconSize - 16;
            var pref = label.GetPreferredValues(t.text, 9999, 100);
            var le = Ui.Size(label, Mathf.Min(pref.x + 4, textMax), -1);
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var minH = rt.gameObject.AddComponent<LayoutElement>();
            minH.minHeight = 104;
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.alpha = 0;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            live.Add(new Item { Rt = rt, Group = g });
        }

        public void Tick(float dt)
        {
            while (queue.Count > 0 && live.Count < 2) Spawn(queue.Dequeue());
            var y = -host.Metrics.SafeT;
            var reduced = host.Options.ReducedMotion;
            var bottomY = host.Metrics.SafeB + 24f;
            for (var i = 0; i < live.Count; i++)
            {
                var it = live[i];
                it.Age += dt;
                float a, slide;
                if (it.Age < 0.16f) { a = it.Age / 0.16f; slide = reduced ? 0 : 24 * (1 - Tween.EaseOut(a)); }
                else if (it.Age < 0.16f + it.Hold) { a = 1; slide = 0; }
                else { it.Leaving = true; a = 1 - (it.Age - 0.16f - it.Hold) / 0.2f; slide = 0; }
                it.Group.alpha = Mathf.Clamp01(a);
                if (AtBottom)
                {
                    // In the open overlay's header band, right of its title and left of its Close button.
                    var m = host.Metrics;
                    var panelRight = (m.W + m.PanelWidth()) * 0.5f;
                    it.Rt.anchorMin = it.Rt.anchorMax = it.Rt.pivot = new Vector2(1, 1);
                    it.Rt.anchoredPosition = new Vector2(-(m.W - panelRight) - 176 - 48, -(m.SafeT + 64) + slide - bottomY + m.SafeB + 24);
                    bottomY += it.Rt.rect.height + 16;
                }
                else
                {
                    it.Rt.anchorMin = it.Rt.anchorMax = it.Rt.pivot = new Vector2(0.5f, 1);
                    it.Rt.anchoredPosition = new Vector2(0, y + slide);
                    y -= it.Rt.rect.height + 16;
                }
                if (a <= 0 && it.Leaving)
                {
                    Destroy(it.Rt.gameObject);
                    live.RemoveAt(i);
                    i--;
                }
            }
            Bottom = AtBottom ? 0 : -y - 16;
            if (live.Count == 0) Bottom = 0;
        }
    }

    /// <summary>The name label and interact prompt over the focused thing, in world space but clamped to the screen.</summary>
    public sealed class WorldPrompt : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, label, prompt;
        Image labelFlap;
        TextMeshProUGUI labelText, verbText;
        RectTransform keyCap, actionDot;
        CanvasGroup group;
        Interactable current;
        float show; // 0..1
        string dye;

        public void Build(IMarketHost h, RectTransform r)
        {
            host = h;
            root = Ui.Rect("Prompt", r);
            root.anchorMin = root.anchorMax = new Vector2(0, 0);
            root.pivot = new Vector2(0.5f, 1);
            root.sizeDelta = new Vector2(10, 10);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0;
            group.blocksRaycasts = false;

            labelFlap = Ui.Sliced(root, "panels/flap_cream", "Label");
            label = labelFlap.rectTransform;
            label.anchorMin = label.anchorMax = new Vector2(0.5f, 1);
            label.pivot = new Vector2(0.5f, 1);
            var lrow = Ui.Row(label, 0, TextAnchor.MiddleCenter);
            lrow.padding = new RectOffset(40, 40, 16, 32);
            labelText = Ui.Text(label, "", true, 72, Palette.Ink, TextAlignmentOptions.Center, 72);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            var f1 = label.gameObject.AddComponent<ContentSizeFitter>();
            f1.horizontalFit = f1.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var plate = Ui.Sliced(root, "panels/panel_cloth", "Plate");
            prompt = plate.rectTransform;
            prompt.anchorMin = prompt.anchorMax = new Vector2(0.5f, 1);
            prompt.pivot = new Vector2(0.5f, 1);
            prompt.anchoredPosition = new Vector2(0, -128);
            var prow = Ui.Row(prompt, 16, TextAnchor.MiddleCenter);
            prow.padding = new RectOffset(32, 48, 20, 32);
            keyCap = Ui.KeyCap(prompt, "E");
            actionDot = Ui.Image(prompt, host.Art.Ui("touch/btn_action"), "Action").rectTransform;
            Ui.Size(actionDot.GetComponent<Image>(), 72, 76);
            var tap = Ui.Icon(actionDot, "tap", Palette.Ink, 48);
            tap.rectTransform.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -10), new Vector2(48, 48));
            verbText = Ui.Text(prompt, "", false, 48, Palette.Ink, TextAlignmentOptions.Left, 60);
            verbText.textWrappingMode = TextWrappingModes.NoWrap;
            var f2 = prompt.gameObject.AddComponent<ContentSizeFitter>();
            f2.horizontalFit = f2.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        public RectTransform PromptPlate => prompt;

        public void Set(Interactable target)
        {
            if (target != null && target != current)
            {
                labelText.text = target.Name;
                verbText.text = target.Verb;
                if (dye != target.Dye)
                {
                    dye = target.Dye;
                    labelFlap.sprite = host.Art.Ui("panels/flap_" + dye);
                    labelText.color = Palette.OnDye(dye);
                }
                if (current == null) show = 0;
            }
            if (target != null) current = target;
            else if (show <= 0) current = null;
            targetOn = target != null;
        }

        bool targetOn;
        Interactable laidOut;
        bool laidOutTouch;

        public void Tick(CameraRig rig, float dt, float toastBottom)
        {
            show = Mathf.MoveTowards(show, targetOn ? 1 : 0, dt / (targetOn ? 0.12f : 0.1f));
            group.alpha = show;
            if (current == null || show <= 0) { if (show <= 0) current = null; return; }
            // Touch and a headset browser's pointer show the tap mark instead of the E key; in VR the key is the A button.
            var vr = host.InVr;
            var touch = !vr && (host.TouchMode || host.HeadsetPointer);
            var capText = keyCap.GetComponentInChildren<TMPro.TMP_Text>();
            var cap = vr ? "A" : "E";
            if (capText != null && capText.text != cap) { capText.text = cap; laidOut = null; }
            if (keyCap.gameObject.activeSelf == touch) keyCap.gameObject.SetActive(!touch);
            if (actionDot.gameObject.activeSelf != touch) actionDot.gameObject.SetActive(touch);

            var m = host.Metrics;
            if (!rig.TryWorldToScreen(current.LabelPoint, out var sp))
            {
                var player = host.PlayerPosition;
                sp = rig.WorldToScreen(new Vector3(player.x, player.y, -1.5f));
            }
            var k = m.H / Mathf.Max(1, UiScreen.Height);
            var x = sp.x * k;
            var rise = host.Options.ReducedMotion ? 0 : 8 * (1 - show);
            if (current != laidOut || touch != laidOutTouch)
            {
                laidOut = current;
                laidOutTouch = touch;
                LayoutRebuilder.ForceRebuildLayoutImmediate(label);
                LayoutRebuilder.ForceRebuildLayoutImmediate(prompt);
            }
            var halfW = Mathf.Max(label.rect.width, prompt.rect.width) * 0.5f;
            var totalH = 128 + prompt.rect.height;
            // The stack hangs above the anchor: the prompt plate's bottom sits 8 above it, the label 128 above the plate's top.
            var yTop = sp.y * k + 8 + totalH;
            x = Mathf.Clamp(x, m.SafeL + halfW, m.W - m.SafeR - halfW);
            var maxTop = m.H - m.SafeT - (toastBottom > 0 ? toastBottom - m.SafeT + 16 : 0);
            yTop = Mathf.Clamp(yTop, m.SafeB + totalH, maxTop);
            root.anchoredPosition = new Vector2(Mathf.Round(x), Mathf.Round(yTop - rise));
        }
    }
}
