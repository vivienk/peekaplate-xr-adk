using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>The Market Guide content (kiosk tab and Pause → Controls): control rows for the current input, then the goal box.</summary>
    public static class ControlsGuide
    {
        /// <summary>
        /// Builds the guide filling <paramref name="parent"/>; rows start <paramref name="top"/> units below its top edge. The rows and the
        /// goal box scroll together (wheel, drag, or <see cref="Scroll"/>) when they are taller than the panel.
        /// </summary>
        public static RectTransform Build(RectTransform parent, IMarketHost host, float top = 224, float rowGap = 24, float goalBottom = 56)
        {
            var root = Ui.Rect("ControlsGuide", parent).Fill();

            var view = Ui.Rect("View", root).Fill(48, top - 16, 48, Mathf.Max(24, goalBottom - 16));
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 60;
            sr.inertia = false;
            var content = Ui.Rect("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var cvl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            cvl.padding = new RectOffset(24, 56, 16, 16);
            cvl.spacing = 24;
            cvl.childControlWidth = cvl.childControlHeight = true;
            cvl.childForceExpandWidth = true;
            cvl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = view;
            sr.content = content;

            // The slice scrollbar: cloth-shade track with an ink border, wood thumb.
            var track = Ui.Solid(root, Palette.Ink, "Bar").rectTransform;
            track.anchorMin = new Vector2(1, 0);
            track.anchorMax = new Vector2(1, 1);
            track.pivot = new Vector2(1, 0.5f);
            track.offsetMin = new Vector2(-48 - 24, Mathf.Max(24, goalBottom - 16));
            track.offsetMax = new Vector2(-48, -(top - 16));
            Ui.Solid(track, Palette.CreamShade, "Track").rectTransform.Fill(4, 4, 4, 4);
            var area = Ui.Rect("Area", track).Fill(4, 4, 4, 4);
            var thumb = Ui.Solid(area, Palette.Wood, "Thumb");
            thumb.rectTransform.Fill();
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = thumb.rectTransform;
            bar.targetGraphic = thumb;
            sr.verticalScrollbar = bar;
            sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            var grid = Ui.Rect("Grid", content);
            var v = grid.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = rowGap;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            if (host.TouchMode)
            {
                var r1 = Row(grid);
                Item(r1, host, k => { var j = Ui.Image(k, JoystickIcon(), "Joystick"); Ui.Size(j, 80, 80); }, "Drag on the left to walk");
                Item(r1, host, k =>
                {
                    var a = Ui.Image(k, host.Art.Ui("touch/btn_action"), "Action");
                    Ui.Size(a, 72, 76);
                    var ic = Ui.Icon(a.rectTransform, "tap", Palette.Ink);
                    ic.rectTransform.TopLeft(12, 10, 48, 48);
                }, "Action: look, talk, open a menu");
                var r2 = Row(grid);
                Item(r2, host, k => Word(k, "Tap"), "Walk to that spot");
                Item(r2, host, k => { var p = Ui.Icon(k, "pause", Palette.Ink); Ui.Size(p, 48, 48); }, "Pause");
                var r3 = Row(grid, 128);
                Item(r3, host, k => Ui.Size(Ui.Icon(k, "orbit", Palette.Ink), 48, 48), "Drag on the right to look around");
                Item(r3, host, k => Word(k, "Pinch"), "Zoom the street view");
                var r4 = Row(grid);
                Item(r4, host, k => Ui.Size(Ui.Icon(k, "tray", Palette.Ink), 48, 48), "Order tray");
                Item(r4, host, k => Ui.Size(Ui.Icon(k, "orbit", Palette.Ink), 48, 48), "Drag to turn the dish, pinch to zoom");
            }
            else if (host.InVr)
            {
                // Immersive VR: two motion controllers and the head.
                var r1 = Row(grid);
                Item(r1, host, k => Ui.KeyCap(k, "Left stick"), "Walk where you look");
                Item(r1, host, k => Ui.KeyCap(k, "Right stick"), "Snap turn left or right");
                var r2 = Row(grid, 128);
                Item(r2, host, k => Ui.KeyCap(k, "Trigger"), "Point and pull: press, use a stall, hop to the street");
                Item(r2, host, k => { Ui.KeyCap(k, "A"); Ui.KeyCap(k, "X"); }, "Look, talk, open a menu in reach");
                var r3 = Row(grid);
                Item(r3, host, k => { Ui.KeyCap(k, "B"); Ui.KeyCap(k, "Y"); }, "Pause, or close a menu");
                Item(r3, host, k => Ui.KeyCap(k, "Stick click"), "Recenter the view");
                var r4 = Row(grid, 128);
                Item(r4, host, k => Ui.Size(Ui.Icon(k, "orbit", Palette.Ink), 48, 48), "Turn your head or walk your room to look");
                Item(r4, host, k => Ui.Size(Ui.Icon(k, "headset", Palette.Ink), 48, 48), host.VrCanLeave ? "Pause: Exit VR, Seated play, Recenter" : "Pause: Seated play, Recenter, Quit");
                var r5 = Row(grid);
                Item(r5, host, k => Ui.KeyCap(k, "Trigger"), "Drag a dish to turn it");
                Item(r5, host, k => Ui.KeyCap(k, "Right stick"), "Scroll the list you point at");
            }
            else if (host.HeadsetPointer)
            {
                // A headset's browser (PICO and the like): the controller points, its trigger clicks.
                var r1 = Row(grid);
                Item(r1, host, k => Ui.KeyCap(k, "Trigger"), "Click what you point at");
                Item(r1, host, k => Ui.Size(Ui.Icon(k, "tap", Palette.Ink), 48, 48), "Click the street to walk there");
                var r2 = Row(grid, 128);
                Item(r2, host, k => Ui.Size(Ui.Icon(k, "tap", Palette.Ink), 48, 48), "Click a stall: look, talk, open a menu");
                Item(r2, host, k => { var p = Ui.Icon(k, "pause", Palette.Ink); Ui.Size(p, 48, 48); }, "Pause");
                var r3 = Row(grid, 128);
                Item(r3, host, k => Ui.Size(Ui.Icon(k, "orbit", Palette.Ink), 48, 48), "Hold the trigger and drag to look around");
                Item(r3, host, k => Ui.Size(Ui.Icon(k, "tray", Palette.Ink), 48, 48), "Order tray");
                var r4 = Row(grid);
                Item(r4, host, k => Ui.Size(Ui.Icon(k, "passport", Palette.Ink), 48, 48), "Passport");
                Item(r4, host, k => Ui.Size(Ui.Icon(k, "orbit", Palette.Ink), 48, 48), "Drag to turn the dish");
            }
            else
            {
                var r1 = Row(grid);
                Item(r1, host, k => { Ui.KeyCap(k, "W"); Ui.KeyCap(k, "A"); Ui.KeyCap(k, "S"); Ui.KeyCap(k, "D"); }, "Walk (arrow keys too)");
                Item(r1, host, k => { Ui.KeyCap(k, "E"); Ui.KeyCap(k, "Space"); }, "Look, talk, open a menu");
                var r2 = Row(grid);
                Item(r2, host, k => Word(k, "Click"), "Walk to that spot");
                Item(r2, host, k => { Ui.KeyCap(k, "Esc"); Ui.KeyCap(k, "P"); }, "Pause, or close a menu");
                var r3 = Row(grid);
                Item(r3, host, k => Word(k, "Drag"), "Look around (either button)");
                Item(r3, host, k => { Ui.KeyCap(k, "J"); Ui.KeyCap(k, "L"); Ui.KeyCap(k, "I"); Ui.KeyCap(k, "K"); }, "Turn and tilt the view");
                var r4 = Row(grid);
                Item(r4, host, k => { Word(k, "Wheel"); Ui.KeyCap(k, "+"); Ui.KeyCap(k, "−"); }, "Zoom the street view");
                Item(r4, host, k => Ui.KeyCap(k, "R"), "Reset the street view");
                var r5 = Row(grid);
                Item(r5, host, k => Ui.KeyCap(k, "M"), "Market map");
                Item(r5, host, k => Ui.KeyCap(k, "Tab"), "Passport");
                var r6 = Row(grid);
                Item(r6, host, k => Ui.KeyCap(k, "O"), "Order tray");
                Item(r6, host, k => Ui.KeyCap(k, "V"), "View a dish in the AR Portal");
                var r7 = Row(grid, 128);
                Item(r7, host, k => { Word(k, "Drag"); Ui.ArrowCap(k, 180); Ui.ArrowCap(k, 0); Ui.ArrowCap(k, 90); Ui.ArrowCap(k, 270); }, "Turn the dish in the AR Portal");
                Item(r7, host, k => { Word(k, "Wheel"); Ui.KeyCap(k, "+"); Ui.KeyCap(k, "−"); }, "Zoom the dish");
                var r8 = Row(grid, 128);
                Item(r8, host, k => Ui.KeyCap(k, "R"), "Reset the dish view");
                Item(r8, host, k => { Ui.KeyCap(k, "Q"); Ui.KeyCap(k, "E"); }, "Switch tabs (when the tabs are selected)");
            }

            // Goal box (cloth-shade).
            var goal = Ui.Solid(content, Palette.CreamShade, "Goal").rectTransform;
            var gh = Ui.Row(goal, 24, TextAnchor.UpperLeft);
            gh.padding = new RectOffset(24, 24, 16, 16);
            goal.gameObject.AddComponent<LayoutElement>().minHeight = 212;
            var icon = Ui.Icon(goal, "passport", Palette.Ink);
            Ui.Size(icon, 48, 48);
            var col = Ui.Rect("Lines", goal);
            var cv = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cv.childControlWidth = cv.childControlHeight = true;
            cv.childForceExpandWidth = true;
            cv.childForceExpandHeight = false;
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var head = Ui.Text(col, "Stamp all 7 restaurants across 3 districts.", false, 48, Palette.Ink, TextAlignmentOptions.MidlineLeft, 60);
            var hle = head.gameObject.AddComponent<LayoutElement>();
            hle.minHeight = hle.preferredHeight = 60;
            Ui.Text(col, "Open each menu to stamp your passport and save dishes you'd love to taste. View them in the AR Portal and place a demo order at an Order Portal. 28 hidden finds unlock new outfits. Your Market code in the Passport brings your progress back next visit.",
                false, host.Metrics.Narrow ? 48 : 52, Palette.InkSoft, TextAlignmentOptions.Left, 60);
            return root;
        }

        /// <summary>Scrolls a built guide by a fraction of its view (keyboard up/down).</summary>
        public static void Scroll(RectTransform guide, int dir)
        {
            if (guide == null) return;
            var sr = guide.GetComponentInChildren<ScrollRect>();
            if (sr == null) return;
            sr.verticalNormalizedPosition = Mathf.Clamp01(sr.verticalNormalizedPosition + dir * 0.3f);
        }

        static Sprite joystickIcon;

        /// <summary>A small solid joystick glyph (grey disc, cream rim, knob) drawn at the UI's 4-unit pixel grid.</summary>
        static Sprite JoystickIcon()
        {
            if (joystickIcon != null) return joystickIcon;
            const int n = 20;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var rim = Palette.Cream;
            var fill = Palette.Hex(0x5a5f7e);
            var knob = Palette.Hex(0x9a9fbe);
            var ink = Palette.Shadow;
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude;
                    var kd = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f - 1f).magnitude;
                    Color c = Color.clear;
                    if (d <= 10f) c = ink;
                    if (d <= 9f) c = rim;
                    if (d <= 7.6f) c = fill;
                    if (kd <= 4.2f) c = ink;
                    if (kd <= 3.2f) c = knob;
                    tex.SetPixel(x, y, c);
                }
            tex.Apply();
            joystickIcon = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return joystickIcon;
        }

        static RectTransform Row(RectTransform grid, float height = 96)
        {
            var r = Ui.Rect("Row", grid);
            var le = r.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            return r;
        }

        /// <summary>Two columns per row: each cell starts at a fixed x (left half, right half + 24) with caps, a 16 gap, then the label.</summary>
        static void Item(RectTransform row, IMarketHost host, System.Action<RectTransform> keys, string label)
        {
            var right = row.childCount > 0;
            var cell = Ui.Rect("Item", row);
            cell.anchorMin = new Vector2(right ? 0.5f : 0f, 0);
            cell.anchorMax = new Vector2(right ? 1f : 0.5f, 1);
            cell.pivot = new Vector2(0, 0.5f);
            cell.offsetMin = new Vector2(right ? 32 : 0, 0);
            cell.offsetMax = Vector2.zero;
            var h = Ui.Row(cell, 16, TextAnchor.MiddleLeft);
            h.childForceExpandWidth = false;
            var k = Ui.Rect("Keys", cell);
            Ui.Row(k, 8, TextAnchor.MiddleLeft);
            keys(k);
            var t = Ui.Text(cell, label, false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Label");
            var tle = t.gameObject.AddComponent<LayoutElement>();
            tle.flexibleWidth = 1;
            tle.preferredWidth = 0;
            tle.minWidth = 0;
        }

        static void Word(RectTransform k, string word)
        {
            var t = Ui.Text(k, word, false, 52, Palette.Ink, TextAlignmentOptions.Left, 60);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }
}
