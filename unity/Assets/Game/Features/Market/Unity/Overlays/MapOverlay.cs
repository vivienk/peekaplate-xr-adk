using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The Market Map, one tab per district: the district's map with restaurant and Order Portal pins, exit labels,
    /// the legend and, on the current district's tab, where the player is (GDD, Market Map; targets ui-map-districts*).
    /// </summary>
    public sealed class MapOverlay : Overlay
    {
        RectTransform inner, body, tabRow, footer;
        RectTransform marker, youLabel;
        readonly System.Collections.Generic.List<RectTransform> placeLabels = new System.Collections.Generic.List<RectTransform>();
        DistrictTabs tabs;
        int page;
        float tile;
        float mapX, mapY;
        MarketLayout shown;

        protected override void Build()
        {
            BuildFrame("cream");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            HeaderTitle(Art.Icon("map"), 96, "Market Map", null, Palette.Ink, 48, Palette.Ink);
            body = Ui.Rect("Body", inner);
            body.Fill();
            body.SetSiblingIndex(0);
            tabRow = Ui.Rect("Tabs", inner);
            tabRow.Fill();
            tabs = new DistrictTabs(tabRow, 40, 176, ShowPage);
            footer = Ui.Rect("Footer", inner);
            Ui.Row(footer, 16, TextAnchor.MiddleLeft);
            Ui.KeyCap(footer, "Q");
            Ui.KeyCap(footer, "E");
            FooterText("Switch district");
            Ui.Size(Ui.Rect("Gap", footer), 32, 1);
            Ui.KeyCap(footer, "Esc");
            Ui.KeyCap(footer, "M");
            FooterText("Close");
        }

        void FooterText(string text)
        {
            var t = Ui.Text(footer, text, false, 48, Palette.InkSoft, TextAlignmentOptions.Left, 56);
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        public override void OnOpen()
        {
            page = Mathf.Max(0, MarketDistricts.IndexOf(Host.DistrictId));
            tabs.Set(page);
            Rebuild();
            Focus.Clear();
            foreach (var t in tabs.Buttons) Focus.Add(t);
            Focus.Add(CloseButton);
            Focus.Set(tabs.Buttons[page]);
        }

        void ShowPage(int i)
        {
            if (i == page) return;
            Host.Audio.Ui("sfx-ui-move");
            page = i;
            tabs.Set(i);
            Rebuild();
        }

        public override void Navigate(Vector2Int dir)
        {
            if (dir.x != 0 && tabs.Has(Focus.Current)) { tabs.Step(Focus, dir.x); return; }
            base.Navigate(dir);
        }

        public override void Submit()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (tabs.Has(Focus.Current) && kb != null && kb.eKey.wasPressedThisFrame) { tabs.Step(Focus, 1); return; }
            base.Submit();
        }

        public override void Relayout()
        {
            base.Relayout();
            Rebuild();
        }

        public override void Tick(float dt)
        {
            tabs.HandleKeys(Focus);
            PlaceMarker();
        }

        /// <summary>World units (tiles, y up) → body position (mockup px, y down).</summary>
        Vector2 ToMap(Vector2 world) => new Vector2(mapX + world.x * tile, mapY + (shown.Height - world.y) * tile);

        void Rebuild()
        {
            OverlayParts.ClearNow(body);
            placeLabels.Clear();
            var m = Host.Metrics;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 16 - 24 - 32;
            var district = MarketDistricts.Ids[page];
            var layout = Host.LayoutOf(district);
            shown = layout;
            var current = district == Host.DistrictId;
            tile = m.Narrow ? 12f : layout.Width >= 44 ? 14f : 16f;
            var mapW = layout.Width * tile;
            var mapH = layout.Height * tile;
            mapX = 48 + 8;
            mapY = 340 + 8;

            var frame = Ui.Solid(body, Palette.Wood, "MapFrame");
            frame.rectTransform.TopLeft(48, 340, mapW + 16, mapH + 16);
            var raw = Ui.Rect("Map", frame.rectTransform).gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            var tex = Host.MapOf(district);
            raw.texture = tex;
            if (tex != null) tex.filterMode = FilterMode.Point;
            raw.rectTransform.Fill(8, 8, 8, 8);

            // Pins: navy 80 with a cream border and the emblem; the visited check at the bottom-right.
            var restaurants = Host.Catalog.InDistrict(district);
            foreach (var r in restaurants)
            {
                var o = layout.Find(r.Id);
                if (o == null) continue;
                var p = ToMap(o.Pivot);
                var pin = OverlayParts.BorderedBox(body, Palette.Navy, Palette.Cream, 4, "Pin " + r.Id);
                pin.rectTransform.TopLeft(p.x - 40, p.y - 80, 80, 80);
                var em = Ui.Image(pin.rectTransform, Art.PackageImage(r.Emblem), "Emblem");
                em.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
                if (Host.Progress.HasStamp(r.Id)) Check(pin.rectTransform);
            }
            var portal = layout.Find("order-portal");
            if (portal != null)
            {
                var p = ToMap(portal.Pivot);
                var pin = OverlayParts.BorderedBox(body, Palette.Navy, Palette.Cream, 4, "Pin portal");
                pin.rectTransform.TopLeft(p.x - 40, p.y - 80, 80, 80);
                var ic = Ui.Icon(pin.rectTransform, "portal", Palette.Cream, 48);
                ic.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
            }
            foreach (var e in layout.Exits)
            {
                var left = e.Rect.center.x < layout.Width * 0.5f;
                var at = ToMap(new Vector2(left ? e.Rect.xMin : e.Rect.xMax, e.Rect.center.y));
                ExitLabel(MarketDistricts.NameOf(e.To), at, left);
            }
            var kiosk = layout.Find("kiosk");
            RectTransform kioskLabel = null;
            if (kiosk != null) placeLabels.Add(kioskLabel = Label("Kiosk", ToMap(kiosk.Pivot + new Vector2(-0.5f, 0.4f))));
            var gate = layout.Find("gate");
            // "Gate" sits left of the gate opening (the player's marker starts in it), right edge 8 left of the marker.
            if (gate != null)
            {
                var g = Label("Gate", Vector2.zero);
                var at = ToMap(gate.Pivot + new Vector2(0, 3.0f));
                var gw = OverlayParts.Width(g.GetComponent<TextMeshProUGUI>());
                g.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Right;
                if (m.Narrow) g.TopLeft(at.x - 28 - 200, at.y + 20, 200, 56); // narrow: a line below, clear of "Kiosk" and the exit label
                else g.TopLeft(at.x - 20 - 8 - 200, at.y - 28, 200, 56);
                placeLabels.Add(g);
                // Narrow: keep "Kiosk" 16 clear of "Gate" on the same row.
                if (m.Narrow && kioskLabel != null)
                {
                    var gateLeft = at.x - 28 - gw;
                    var kt = kioskLabel.GetComponent<TextMeshProUGUI>();
                    var kw = OverlayParts.Width(kt);
                    var kx = kioskLabel.anchoredPosition.x + 100 + kw * 0.5f; // its right edge (centred in a 200 box)
                    if (kx > gateLeft - 16) kioskLabel.anchoredPosition -= new Vector2(kx - (gateLeft - 16), 0);
                }
            }

            marker = null;
            youLabel = null;
            if (current)
            {
                marker = OverlayParts.BorderedBox(body, Palette.Yellow, Palette.Ink, 6, "You").rectTransform;
                youLabel = Label("You", Vector2.zero);
                PlaceMarker();
            }

            // Legend right of the map.
            var lx = 48 + mapW + 16 + 64;
            var lw = iw - 48 - lx;
            // Compact rows (name 52 on 56, status 48 on 52, gap 8) so three restaurants, the portal and "You" fit beside the map.
            var y = 340f;
            foreach (var r in restaurants)
            {
                var visited = Host.Progress.HasStamp(r.Id);
                var em = Ui.Image(body, Art.PackageImage(r.Emblem), "Legend " + r.Id);
                em.rectTransform.TopLeft(lx, y + 12, 64, 64);
                var tw = lw - 88;
                var name = Ui.Text(body, r.Name, false, 52, Palette.Ink, TextAlignmentOptions.TopLeft, 56, "Name");
                var lines = OverlayParts.LineCount(name, tw);
                name.rectTransform.TopLeft(lx + 88, y, tw, lines * 56);
                var st = Ui.Rect("Status", body);
                st.TopLeft(lx + 88, y + lines * 56, tw, 52);
                Ui.Row(st, 8, TextAnchor.MiddleLeft);
                if (visited) Ui.Size(Ui.Icon(st, "check", Palette.FoundGreen), 40, 40);
                var s = Ui.Text(st, visited ? "Visited" : "Not visited yet", false, 48, visited ? Palette.FoundGreen : Palette.InkSoft, TextAlignmentOptions.Left, 52);
                s.textWrappingMode = TextWrappingModes.NoWrap;
                y += lines * 56 + 52 + 8;
            }
            if (portal != null)
            {
                var box = OverlayParts.BorderedBox(body, Palette.Navy, Palette.Cream, 4, "LegendPortal");
                box.rectTransform.TopLeft(lx, y, 64, 64);
                var ic = Ui.Icon(box.rectTransform, "portal", Palette.Cream, 48);
                ic.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
                var t = Ui.Text(body, "Order Portal", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "PortalLabel");
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.rectTransform.TopLeft(lx + 88, y + 2, lw - 88, 60);
                y += 64 + 8;
            }
            if (current)
            {
                var me = OverlayParts.BorderedBox(body, Palette.Yellow, Palette.Ink, 6, "LegendYou");
                me.rectTransform.TopLeft(lx + 12, y + 4, 40, 40);
                var here = Ui.Text(body, "You are here", false, 52, Palette.Ink, TextAlignmentOptions.Left, 48, "YouAreHere");
                here.textWrappingMode = TextWrappingModes.NoWrap;
                here.rectTransform.TopLeft(lx + 88, y, lw - 88, 48);
                y += 48;
            }

            Ui.SetActive(footer, !Host.TouchMode && !Host.HeadsetPointer);
            footer.TopLeft(48, Mathf.Min(ih - 80, Mathf.Max(340 + mapH + 16, y) + 8), iw - 96, 80);
        }

        void Check(RectTransform pin)
        {
            var ok = Ui.Solid(pin, Palette.Ink, "Visited").rectTransform;
            ok.At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(16, -16), new Vector2(44, 44));
            Ui.Solid(ok, Palette.Cream, "Tile").rectTransform.Fill(4, 4, 4, 4);
            var chk = Ui.Icon(ok, "check", Palette.FoundGreen, 32);
            chk.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32, 32));
        }

        void ExitLabel(string text, Vector2 edge, bool left)
        {
            var row = Ui.Rect("Exit " + text, body);
            Ui.Row(row, 4, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            if (left) Ui.Size(Ui.Icon(row, "chev_left", Palette.Cream, 40), 40, 40);
            var t = Ui.Text(row, text, false, 48, Palette.Cream, TextAlignmentOptions.Left, 56);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Outline(t);
            if (!left) Ui.Size(Ui.Icon(row, "chev_right", Palette.Cream, 40), 40, 40);
            var w = OverlayParts.Width(t) + 48;
            // Narrow maps (12 units per tile) lift the label so it clears a pin just below the exit row.
            row.TopLeft(left ? edge.x + 4 : edge.x - 4 - w, edge.y + 8 - (Host.Metrics.Narrow ? 40 : 0), w, 56);
            placeLabels.Add(row);
        }

        RectTransform Label(string text, Vector2 topCentre)
        {
            var t = Ui.Text(body, text, false, 48, Palette.Cream, TextAlignmentOptions.Top, 56, "Label " + text);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Outline(t);
            t.rectTransform.TopLeft(topCentre.x - 100, topCentre.y, 200, 56);
            return t.rectTransform;
        }

        void PlaceMarker()
        {
            if (marker == null || Host == null || shown == null) return;
            var p = ToMap(Host.PlayerPosition);
            marker.TopLeft(p.x - 20, p.y - 20, 40, 40);
            // "You" sits above the marker, right-aligned to it, so it never covers the exit labels beside it.
            youLabel.TopLeft(p.x + 20 - 200, p.y - 20 - 8 - 56, 200, 56);
            youLabel.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.BottomRight;
            // Where "You" would cover a place label, the legend's "You are here" says it instead.
            var you = new Rect(p.x + 20 - OverlayParts.Width(youLabel.GetComponent<TextMeshProUGUI>()), p.y - 84, 200, 56);
            var clear = true;
            foreach (var l in placeLabels)
            {
                var a = l.anchoredPosition;
                if (new Rect(a.x, -a.y, l.sizeDelta.x, l.sizeDelta.y).Overlaps(you)) clear = false;
            }
            Ui.SetActive(youLabel, clear);
        }
    }
}
