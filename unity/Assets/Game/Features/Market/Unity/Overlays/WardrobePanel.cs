using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The 8 × 4 wardrobe (GDD, Wardrobe; targets ui-kiosk-wardrobe-v2*, ui-order-portal-wardrobe): a stage with the current look,
    /// raincoat and headwear swatches, padlocks and "Find n" on items not yet unlocked. Shared by the kiosk and every Order Portal.
    /// </summary>
    public sealed class WardrobePanel
    {
        readonly IMarketHost host;
        readonly RectTransform root;
        readonly RectTransform stage;
        readonly Image preview, flapPreview;
        readonly TextMeshProUGUI raincoatLabel, headwearLabel;
        readonly UiButton[] coats = new UiButton[MarketProgress.Coats.Length];
        readonly UiButton[] hats = new UiButton[MarketProgress.Hats.Length];
        readonly Dictionary<UiButton, Swatch> parts = new Dictionary<UiButton, Swatch>();

        sealed class Swatch
        {
            public string Id;
            public string Name;
            public bool Coat;
            public Image Locked, Mark, Padlock, Lead;
            public RectTransform Tick;
        }

        public RectTransform Root => root;

        /// <param name="parent">Where the wardrobe sits (positions are in its top-left coordinates).</param>
        /// <param name="headerFlap">The header's small second flap, which shows the look in narrow mode.</param>
        public WardrobePanel(IMarketHost host, RectTransform parent, RectTransform headerFlap)
        {
            this.host = host;
            root = Ui.Rect("Wardrobe", parent).Fill();
            stage = Ui.Solid(root, Palette.CreamShade, "Stage").rectTransform;
            preview = Ui.Image(stage, null, "Preview");
            preview.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(128, 192));
            var look = Ui.Text(stage, "Your look", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "YourLook");
            look.rectTransform.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -372), new Vector2(256, 60));
            if (headerFlap != null)
            {
                flapPreview = Ui.Image(headerFlap, null, "LookPreview");
                flapPreview.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(64, 96));
                flapPreview.gameObject.SetActive(false);
            }

            raincoatLabel = Ui.Text(root, "Raincoat", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Raincoat");
            headwearLabel = Ui.Text(root, "Headwear", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Headwear");
            for (var i = 0; i < coats.Length; i++)
            {
                var colour = Palette.Hex(MarketProgress.CoatSwatches[i]);
                coats[i] = MakeSwatch(MarketProgress.Coats[i], MarketProgress.CoatNames[i], true, s =>
                {
                    var outer = Ui.Solid(s, Palette.Ink, "Colour");
                    Ui.Size(outer, 48, 48);
                    Ui.Solid(outer.rectTransform, colour, "Fill").rectTransform.Fill(4, 4, 4, 4);
                    return outer;
                });
            }
            for (var i = 0; i < hats.Length; i++)
            {
                var icon = MarketProgress.Hats[i];
                hats[i] = MakeSwatch(icon, MarketProgress.HatNames[i], false, s =>
                {
                    var img = Ui.Icon(s, icon, Palette.Ink);
                    Ui.Size(img, 48, 48);
                    return img;
                });
            }
        }

        UiButton MakeSwatch(string id, string name, bool coat, System.Func<RectTransform, Image> lead)
        {
            var b = UiButton.Create(root, "Swatch " + name);
            // The locked skin sits over the cloth tab (the button stays pressable so the toast can teach the threshold).
            var locked = Ui.Sliced(b.Body.rectTransform, "buttons/btn_disabled", "LockedSkin");
            locked.rectTransform.Fill();
            locked.transform.SetSiblingIndex(0);
            var mark = Ui.Sliced(b.Body.rectTransform, "buttons/tab_selected_mark", "Selected");
            mark.rectTransform.Fill();
            mark.transform.SetSiblingIndex(0);
            b.WithLabel(name);
            b.Label.alignment = TextAlignmentOptions.Left;
            var row = b.Content.GetComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleLeft;
            row.padding = new RectOffset(4, 4, 0, 0);
            row.spacing = 8;
            var l = lead(b.Content);
            l.transform.SetAsFirstSibling();
            var pad = Ui.Icon(coat ? l.rectTransform : b.Content, "padlock", Palette.Ink);
            if (coat)
            {
                pad.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
                pad.color = id == "midnight" ? Palette.Cream : Palette.Ink;
            }
            else
            {
                Ui.Size(pad, 48, 48);
                pad.transform.SetSiblingIndex(1);
                pad.color = Palette.Disabled;
            }
            var tick = Ui.Solid(b.Body.rectTransform, Palette.Ink, "Tick").rectTransform;
            tick.At(new Vector2(1, 1), new Vector2(1, 1), new Vector2(28, 28), new Vector2(56, 56));
            var check = Ui.Icon(tick, "check", Palette.Gold);
            check.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48, 48));
            parts[b] = new Swatch { Id = id, Name = name, Coat = coat, Locked = locked, Mark = mark, Padlock = pad, Lead = l, Tick = tick };
            b.OnClick = () =>
            {
                var p = host.Progress;
                if (coat) host.TrySetOutfit(id, p.Hat);
                else host.TrySetOutfit(p.Coat, id);
                Refresh();
            };
            return b;
        }

        public void SetActive(bool on)
        {
            Ui.SetActive(root, on);
            if (flapPreview != null) Ui.SetActive(flapPreview, on && host.Metrics.Narrow);
        }

        /// <summary>Lays the wardrobe out from (x0, top) in the parent's top-left coordinates (top = the stage's top edge).</summary>
        public void Layout(float x0, float top)
        {
            var narrow = host.Metrics.Narrow;
            stage.gameObject.SetActive(!narrow);
            stage.TopLeft(x0, top, 256, 572);
            if (flapPreview != null) flapPreview.gameObject.SetActive(narrow && root.gameObject.activeSelf);
            var ox = narrow ? x0 : x0 + 304;
            var w = narrow ? 294f : 302f;
            raincoatLabel.rectTransform.TopLeft(ox, top, 4 * w, 60);
            for (var i = 0; i < coats.Length; i++)
                coats[i].Rect.TopLeft(ox + (i % 4) * (w + 24), top + 70 + (i / 4) * 156, w, 132);
            headwearLabel.rectTransform.TopLeft(ox, top + 70 + 312 - 4, 4 * w, 60);
            for (var i = 0; i < hats.Length; i++)
                hats[i].Rect.TopLeft(ox + i * (w + 24), top + 70 + 312 + 60, w, 132);
            Refresh();
        }

        public void AddFocus(FocusGroup focus)
        {
            foreach (var c in coats) focus.Add(c);
            foreach (var h in hats) focus.Add(h);
        }

        /// <summary>The current raincoat's swatch (default focus).</summary>
        public UiButton CurrentCoat => coats[Mathf.Max(0, System.Array.IndexOf(MarketProgress.Coats, host.Progress.Coat))];

        public void Refresh()
        {
            var p = host.Progress;
            foreach (var kv in parts)
            {
                var b = kv.Key;
                var s = kv.Value;
                var open = p.IsUnlocked(s.Id);
                var selected = open && (s.Coat ? p.Coat == s.Id : p.Hat == s.Id);
                s.Locked.gameObject.SetActive(!open);
                s.Mark.gameObject.SetActive(selected);
                s.Tick.gameObject.SetActive(selected);
                s.Padlock.gameObject.SetActive(!open);
                if (!s.Coat) s.Lead.gameObject.SetActive(open);
                b.Label.text = open ? s.Name : s.Name + "\nFind " + MarketProgress.Threshold(s.Id);
                b.Label.color = open ? Palette.Ink : Palette.Disabled;
                b.Label.fontSize = open ? 48 : 48;
                Ui.SetLineHeight(b.Label, open ? 60 : 44);
            }
            var sprite = host.PlayerSprite(p.Coat, p.Hat, 0);
            preview.sprite = sprite;
            if (flapPreview != null) flapPreview.sprite = sprite;
            if (sprite != null && sprite.texture != null) sprite.texture.filterMode = FilterMode.Point;
        }
    }
}
