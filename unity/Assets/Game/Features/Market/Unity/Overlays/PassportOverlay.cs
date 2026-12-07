using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The Market Passport, one page per district: its restaurant stamps, its hidden finds by category, the market totals,
    /// and the Market code button (GDD, Passport; targets ui-passport-districts, ui-passport-districts-d2).
    /// </summary>
    public sealed class PassportOverlay : Overlay
    {
        static readonly float[] Rotations = { -3f, 2f, -1f };

        /// <summary>Finds per district page: row label, then (find id, icon) per slot.</summary>
        static readonly (string label, (string id, string icon)[] slots)[][] Pages =
        {
            new[]
            {
                ("Black cats", new[] { ("cat-1", "cat"), ("cat-2", "cat"), ("cat-3", "cat") }),
                ("Puddle charms", new[] { ("charm-koi", "charm"), ("charm-moon", "charm"), ("charm-star", "charm") }),
                ("Street people", new[] { ("npc-suzu", "person"), ("npc-kenta", "person"), ("npc-rin", "person") }),
                ("Holo ads", new[] { ("ad-1", "holo"), ("ad-2", "holo"), ("ad-3", "holo") }),
            },
            new[]
            {
                ("Cats", new[] { ("cat-4", "cat"), ("cat-5", "cat") }),
                ("Charms", new[] { ("charm-jade", "charm"), ("charm-blossom", "charm") }),
                ("People", new[] { ("npc-mei", "person"), ("npc-jun", "person") }),
                ("Ad & wish board", new[] { ("ad-4", "holo"), ("wish-board", "lantern") }),
            },
            new[]
            {
                ("Cats", new[] { ("cat-6", "cat"), ("cat-7", "cat") }),
                ("Charms", new[] { ("charm-shell", "charm"), ("charm-anchor", "charm") }),
                ("People", new[] { ("npc-ola", "person"), ("npc-pip", "person") }),
                ("Ad & bottle", new[] { ("ad-5", "holo"), ("bottle", "charm") }),
            },
        };

        RectTransform inner, body, tabRow;
        DistrictTabs tabs;
        UiButton codeButton;
        int page;

        protected override void Build()
        {
            BuildFrame("cream");
            inner = OverlayParts.Inner(Panel);
            OverlayParts.AlignFrame(Header, CloseButton);
            HeaderTitle(Art.Icon("passport"), 96, "Market Passport", null, Palette.Ink, 48, Palette.Ink);
            body = Ui.Rect("Body", inner);
            body.Fill();
            body.SetSiblingIndex(0);
            tabRow = Ui.Rect("Tabs", inner);
            tabRow.Fill();
            tabs = new DistrictTabs(tabRow, 40, 176, ShowPage);
            codeButton = UiButton.Create(tabRow, "Market code");
            codeButton.WithLabel("Market code", "code");
            codeButton.OnClick = () => { Host.Audio.Ui("sfx-ui-select"); Host.Open(OverlayId.MarketCode, true); };
        }

        public override void OnOpen()
        {
            page = Mathf.Max(0, MarketDistricts.IndexOf(Host.DistrictId));
            tabs.Set(page);
            Rebuild();
            Focus.Clear();
            foreach (var t in tabs.Buttons) Focus.Add(t);
            Focus.Add(codeButton);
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

        public override void Tick(float dt) => tabs.HandleKeys(Focus);

        public override void Relayout()
        {
            base.Relayout();
            Rebuild();
        }

        void Rebuild()
        {
            OverlayParts.ClearNow(body);
            var m = Host.Metrics;
            var narrow = m.Narrow;
            var iw = m.PanelWidth(PanelCap) - 48;
            var ih = PanelHeight - 16 - 24 - 32;
            var progress = Host.Progress;
            var district = MarketDistricts.Ids[page];
            var restaurants = Host.Catalog.InDistrict(district);

            // The Market code button sits right of the tabs, or at the bottom row's right end when narrow.
            var cw = Mathf.Ceil(codeButton.Label.GetPreferredValues("Market code").x + 48 + 16 + 2 * 24 + 40);
            if (narrow) codeButton.Rect.TopLeft(iw - 40 - cw, ih - 40 - 132, cw, 132);
            else codeButton.Rect.TopLeft(iw - 40 - cw, 176, cw, 132);

            // Left: the district's stamps (pad 208, stamp ×3, name, status; narrow: pad 176, stamp ×2).
            var top = narrow ? 328f : 352f;
            var slotW = narrow ? 200f : 224f;
            var padS = narrow ? 176f : 208f;
            for (var i = 0; i < restaurants.Count; i++)
            {
                var r = restaurants[i];
                var stamped = progress.HasStamp(r.Id);
                var x = 48 + i * (slotW + 24);
                var pad = Ui.Solid(body, Palette.CreamShade, "Pad " + r.Id);
                pad.rectTransform.TopLeft(x + (slotW - padS) / 2, top, padS, padS);
                var stamp = Ui.Image(pad.rectTransform, Art.PackageImage(stamped ? r.Stamp : r.StampEmpty), "Stamp");
                var ss = narrow ? 128f : 192f;
                stamp.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ss, ss));
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, stamped ? Rotations[i % Rotations.Length] : 0);
                var name = Ui.Text(body, r.Name, true, narrow ? 48 : 56, Palette.Ink, TextAlignmentOptions.Top, narrow ? 52 : 56, "Name");
                name.textWrappingMode = TextWrappingModes.Normal;
                // Wrap at word breaks only: a word wider than the column steps the size down instead of breaking.
                foreach (var word in r.Name.Split(' '))
                    while (name.fontSize > 40 && name.GetPreferredValues(word).x > slotW) name.fontSize -= 4;
                var lineH = narrow ? 52f : 56f;
                var nameLines = Mathf.Min(2, OverlayParts.LineCount(name, slotW));
                name.rectTransform.TopLeft(x, top + padS + 12, slotW, nameLines * lineH);
                var status = Ui.Text(body, stamped ? "Stamped" : "Not <nobr>visited yet</nobr>", false, 48, Palette.InkSoft, TextAlignmentOptions.Top, 52, "Status");
                status.textWrappingMode = TextWrappingModes.Normal;
                status.rectTransform.TopLeft(x - 12, top + padS + 12 + nameLines * lineH + 4, slotW + 24, 104);
            }
            var stampsRight = 48 + restaurants.Count * (slotW + 24);

            // Right: "<District> finds n/m", then four rows of slots.
            var rows = Pages[page];
            var slots = rows[0].slots.Length;
            var labelW = narrow ? 320f : 340f;
            var slotSize = narrow ? 64f : 80f;
            var rowPitch = narrow ? 72f : 88f;
            var slotStep = narrow ? 72f : 96f;
            var rightW = labelW + (narrow ? 16 : 0) + slots * slotStep;
            var total = 0;
            var found = 0;
            foreach (var row in rows) foreach (var sl in row.slots) { total++; if (progress.HasFind(sl.id)) found++; }
            var title = Ui.Rect("FindsTitle", body);
            Ui.Row(title, 16, TextAnchor.MiddleLeft);
            Ui.Size(Ui.Icon(title, "charm", Palette.Ink), 48, 48);
            var tt = Ui.Text(title, MarketDistricts.Names[page] + " finds " + found + "/" + total, true, narrow ? 64 : 72, Palette.Ink, TextAlignmentOptions.Left, 72);
            tt.textWrappingMode = TextWrappingModes.NoWrap;
            // The block is right-aligned; a long title pushes it left so nothing passes the panel edge.
            var rx = Mathf.Max(stampsRight, iw - 48 - Mathf.Max(rightW, OverlayParts.Width(tt) + 64));
            title.TopLeft(rx, top, iw - 48 - rx, 72);
            for (var r = 0; r < rows.Length; r++)
            {
                var gy = top + 88 + r * rowPitch;
                var lab = Ui.Text(body, rows[r].label, false, 48, Palette.Ink, TextAlignmentOptions.Left, 56, rows[r].label);
                lab.textWrappingMode = TextWrappingModes.NoWrap;
                lab.rectTransform.TopLeft(rx, gy, labelW, slotSize);
                for (var k = 0; k < rows[r].slots.Length; k++)
                {
                    var (id, icon) = rows[r].slots[k];
                    var sx = rx + labelW + (narrow ? 16 : 0) + k * slotStep;
                    if (progress.HasFind(id))
                    {
                        var box = OverlayParts.BorderedBox(body, Palette.Gold, Palette.Ink, 4, "Found " + id);
                        box.rectTransform.TopLeft(sx, gy, slotSize, slotSize);
                        var ic = Ui.Icon(box.rectTransform, icon, Palette.Ink);
                        ic.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
                    }
                    else
                    {
                        var slot = Ui.Rect("Unfound " + id, body);
                        slot.TopLeft(sx, gy, slotSize, slotSize);
                        OverlayParts.DashedBorder(slot, slotSize, Palette.InkSoft);
                        var q = Ui.Text(slot, "?", false, 52, Palette.InkSoft, TextAlignmentOptions.Center, 60, "Q");
                        q.rectTransform.Fill();
                    }
                }
            }

            // Bottom: the market totals.
            var orders = progress.OrdersPlaced > 9 ? "9+" : progress.OrdersPlaced.ToString();
            var totals = Ui.Text(body, "Stamps " + progress.Stamps.Count + "/" + Host.Catalog.Restaurants.Count + " · Finds " + progress.Finds.Count + "/" +
                MarketProgress.FindTotal + " · Orders " + orders, true, narrow ? 52 : 72, Palette.Ink, TextAlignmentOptions.Left, narrow ? 60 : 72, "Totals");
            totals.textWrappingMode = TextWrappingModes.NoWrap;
            totals.rectTransform.TopLeft(48, narrow ? ih - 40 - 132 + 32 : ih - 40 - 68, narrow ? iw - 96 - cw - 24 : iw - 96, 72);
        }
    }
}
