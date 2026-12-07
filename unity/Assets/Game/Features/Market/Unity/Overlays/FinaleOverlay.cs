using System;
using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The Grand finale ("Market complete!"): orange banner, the seven stamps landing, the Tasting List, finds and orders tally,
    /// and Keep wandering / See my Tasting List / Show market code. <see cref="DistrictFinaleOverlay"/> reuses it for a district's card.
    /// </summary>
    public class FinaleOverlay : Overlay
    {
        /// <summary>Null for the Grand finale; a district id for that district's finale card.</summary>
        protected string District;
        protected virtual bool Grand => true;
        protected override float ScrimAlpha => Grand ? 0.87f : 0.78f;
        TextMeshProUGUI titleText, subText, ordersStat, cardLine;
        RectTransform stats;
        UiButton codeButton;
        readonly List<Image> bannerFlapImages = new List<Image>();

        RectTransform banner, bannerFlaps, card, stampRow;
        CanvasGroup bannerGroup;
        TextMeshProUGUI tastingStat, findsStat;
        UiButton keep, seeList;
        readonly List<Image> stamps = new List<Image>();
        readonly List<RectTransform> lanterns = new List<RectTransform>();
        readonly List<Vector2> lanternHome = new List<Vector2>();
        static readonly float[] StampTilt = { -3f, 2f, -1f };
        // Lantern placements from the mockup (x as a fraction of the width, y from the top, size).
        static readonly Vector3[] LanternSpots =
        {
            new Vector3(0.094f, 700, 96), new Vector3(0.865f, 560, 144), new Vector3(0.167f, 420, 48),
            new Vector3(0.802f, 880, 48), new Vector3(0.04f, 980, 72), new Vector3(0.94f, 300, 72),
        };

        protected override void Build()
        {
            Scrim = Ui.Solid(Root, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, ScrimAlpha), "Scrim");
            Scrim.rectTransform.Fill();
            Scrim.raycastTarget = true;

            foreach (var spot in Grand ? LanternSpots : new Vector3[0])
            {
                var l = Ui.Icon(Root, "lantern", Palette.Gold, spot.z);
                lanterns.Add(l.rectTransform);
                lanternHome.Add(Vector2.zero);
            }

            // Banner: rail + three red flaps (1:3:1, 300 tall), title text over them.
            banner = Ui.Rect("Banner", Root);
            bannerGroup = banner.gameObject.AddComponent<CanvasGroup>();
            bannerFlaps = Ui.Rect("Flaps", banner);
            bannerFlaps.anchorMin = new Vector2(0, 1);
            bannerFlaps.anchorMax = new Vector2(1, 1);
            bannerFlaps.pivot = new Vector2(0.5f, 1);
            var flapH = Grand ? 300 : 176;
            bannerFlaps.offsetMin = new Vector2(0, -24 - flapH);
            bannerFlaps.offsetMax = new Vector2(0, -24);
            var row = Ui.Row(bannerFlaps, 8, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            foreach (var wgt in new float[] { 1, 5, 1 })
            {
                var f = Ui.Sliced(bannerFlaps, Grand ? "panels/flap_red" : "panels/flap_cream", "Flap");
                bannerFlapImages.Add(f);
                var le = f.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = wgt;
                le.preferredWidth = 0;
            }
            var rail = Ui.Sliced(banner, "panels/rail_wood", "Rail").rectTransform;
            rail.anchorMin = new Vector2(0, 1);
            rail.anchorMax = new Vector2(1, 1);
            rail.pivot = new Vector2(0.5f, 1);
            rail.offsetMin = new Vector2(-40, -32);
            rail.offsetMax = new Vector2(40, 0);
            // Text on the orange banner is ink (cream on orange fails contrast).
            var t1 = Ui.Text(banner, "Market complete!", true, Grand ? 176 : 96, Palette.Ink, TextAlignmentOptions.Center, Grand ? 160 : 88, "Title");
            t1.rectTransform.anchorMin = new Vector2(0, 1);
            t1.rectTransform.anchorMax = new Vector2(1, 1);
            t1.rectTransform.pivot = new Vector2(0.5f, 1);
            t1.rectTransform.offsetMin = Grand ? new Vector2(0, -56 - 160) : new Vector2(0, -24 - 160);
            t1.rectTransform.offsetMax = Grand ? new Vector2(0, -56) : new Vector2(0, -24 - 8);
            t1.textWrappingMode = TextWrappingModes.NoWrap;
            titleText = t1;
            if (Grand)
            {
                var t2 = Ui.Text(banner, "All seven restaurants stamped. The whole market glows.", false, 52, Palette.Ink,
                    TextAlignmentOptions.Center, 60, "Sub");
                t2.rectTransform.anchorMin = new Vector2(0, 1);
                t2.rectTransform.anchorMax = new Vector2(1, 1);
                t2.rectTransform.pivot = new Vector2(0.5f, 1);
                t2.rectTransform.offsetMin = new Vector2(24, -216 - 60);
                t2.rectTransform.offsetMax = new Vector2(-24, -216);
                subText = t2;
            }

            // Card.
            var cardImg = Ui.Sliced(Root, "panels/panel_cloth", "Card");
            cardImg.raycastTarget = true;
            card = cardImg.rectTransform;
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = Grand ? new RectOffset(48, 48, 24, 24) : new RectOffset(48, 48, 24, 24);
            v.spacing = 24;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            stampRow = Ui.Rect("Stamps", card);
            var sh = Ui.Row(stampRow, Grand ? 16 : 48, TextAnchor.MiddleCenter);
            sh.childControlWidth = sh.childControlHeight = false;
            Ui.Size(stampRow, -1, 192);

            if (Grand)
            {
                stats = Ui.Rect("Stats", card);
                Ui.Row(stats, 64, TextAnchor.MiddleCenter);
                tastingStat = Stat(stats, "heart", Palette.Red);
                findsStat = Stat(stats, "charm", Palette.Ink);
                ordersStat = Stat(stats, "tray", Palette.Ink);
            }
            else
            {
                cardLine = Ui.Text(card, "", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "Line");
                cardLine.textWrappingMode = TextWrappingModes.Normal;
            }

            var btns = Ui.Rect("Buttons", card);
            var bh = Ui.Row(btns, 48, TextAnchor.MiddleCenter);
            bh.childControlWidth = bh.childControlHeight = false;
            bh.padding = new RectOffset(0, 0, 8, 0);
            Ui.Size(btns, -1, 140);
            keep = UiButton.Create(btns, "Keep wandering", ButtonSkin.Primary);
            keep.WithLabel("Keep wandering");
            keep.Rect.sizeDelta = new Vector2(Width(keep, false), 132);
            keep.OnClick = () => { Host.Audio.Ui("sfx-ui-select"); Host.CloseTop(); };
            if (!Grand) return;
            seeList = UiButton.Create(btns, "See my Tasting List");
            seeList.WithLabel("See my Tasting List", "heart", Palette.Red);
            Ui.InkOutline(seeList.IconImage);
            seeList.Rect.sizeDelta = new Vector2(Width(seeList, true), 132);
            seeList.OnClick = () => { Host.Audio.Ui("sfx-ui-select"); Host.Open(OverlayId.Tasting); };
            codeButton = UiButton.Create(btns, "Show market code");
            codeButton.WithLabel("Show market code", "code");
            codeButton.Rect.sizeDelta = new Vector2(Width(codeButton, true), 132);
            codeButton.OnClick = () => { Host.Audio.Ui("sfx-ui-select"); Host.Open(OverlayId.MarketCode, true); };
        }

        TextMeshProUGUI Stat(RectTransform parent, string icon, Color tint)
        {
            var box = Ui.Rect("Stat", parent);
            Ui.Row(box, 16, TextAnchor.MiddleCenter);
            var ic = Ui.Icon(box, icon, tint);
            if (icon == "heart") Ui.InkOutline(ic);
            Ui.Size(ic, 48, 48);
            var t = Ui.Text(box, "", true, 72, Palette.Ink, TextAlignmentOptions.Left, 72);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        static float Width(UiButton b, bool icon) =>
            Mathf.Ceil(b.Label.GetPreferredValues(b.Label.text).x + (icon ? 64 : 0) + 2 * 32 + 40);

        public override void OnOpen()
        {
            Focus.ShowRing = !Host.TouchMode;
            var p = Host.Progress;
            var restaurants = Grand ? Host.Catalog.Restaurants : Host.Catalog.InDistrict(District);
            if (Grand)
            {
                var n = p.Tasting.Count;
                tastingStat.text = "Tasting List: " + n + (n == 1 ? " dish" : " dishes");
                findsStat.text = "Hidden finds: " + p.Finds.Count + "/" + MarketProgress.FindTotal;
                ordersStat.text = "Orders placed: " + p.OrdersPlaced;
            }
            else
            {
                titleText.text = MarketDistricts.NameOf(District) + " complete!";
                cardLine.text = restaurants.Count >= 3 ? "All three restaurants stamped." : "Both restaurants stamped.";
            }

            foreach (var s in stamps) Destroy(s.gameObject);
            stamps.Clear();
            for (var i = 0; i < restaurants.Count; i++)
            {
                var r = restaurants[i];
                var img = Ui.Image(stampRow, Art.PackageImage(p.HasStamp(r.Id) ? r.Stamp : r.StampEmpty), "Stamp " + r.Id);
                img.rectTransform.localEulerAngles = new Vector3(0, 0, Tilt(i));
                stamps.Add(img);
            }

            Focus.Clear();
            Focus.Add(keep);
            if (Grand)
            {
                Focus.Add(seeList);
                Focus.Add(codeButton);
            }
            Focus.Set(keep);
        }

        /// <summary>Stamp tilts: −3°, 2°, −1° for a district; −3° … 3° across the seven.</summary>
        float Tilt(int i) => Grand ? new[] { -3f, 2f, -1f, 3f, -2f, 1f, -3f }[i % 7] : StampTilt[i % StampTilt.Length];

        public override void Relayout()
        {
            var m = Host.Metrics;
            var narrow = m.Narrow;
            var bw = Grand ? Mathf.Min(1680, m.SafeWidth) : Mathf.Min(1400, m.W - 96);
            var bh = Grand ? 300 : 176;
            var top = Grand ? 40 : 160;
            banner.At(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(m.SafeCenterX, -top), new Vector2(bw, 24 + bh));
            titleText.fontSize = Grand && narrow ? 144 : Grand ? 176 : 96;
            var cw = Mathf.Min(Grand ? 1680 : 1400, m.SafeWidth);
            card.At(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(m.SafeCenterX, -(top + 24 + bh + 24)), new Vector2(cw, card.sizeDelta.y));
            card.GetComponent<VerticalLayoutGroup>().spacing = narrow ? 16 : 24;
            var size = Grand && narrow ? 128 : 192;
            if (Grand)
            {
                // Narrow screens: the subtitle shrinks to stay inside the centre flap; stats and buttons tighten to fit the card.
                var inset = bw / 7f + 24;
                subText.rectTransform.offsetMin = new Vector2(inset, subText.rectTransform.offsetMin.y);
                subText.rectTransform.offsetMax = new Vector2(-inset, subText.rectTransform.offsetMax.y);
                // Narrow: the subtitle wraps to two lines inside the centre flap under a 144 title (target ui-grand-finale).
                subText.enableAutoSizing = false;
                subText.fontSize = 52;
                subText.textWrappingMode = narrow ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
                subText.rectTransform.offsetMax = new Vector2(subText.rectTransform.offsetMax.x, narrow ? -196 : -216);
                subText.rectTransform.offsetMin = new Vector2(subText.rectTransform.offsetMin.x, narrow ? -196 - 120 : -216 - 60);
                titleText.rectTransform.offsetMax = new Vector2(0, narrow ? -48 : -56);
                titleText.rectTransform.offsetMin = new Vector2(0, narrow ? -48 - 144 : -56 - 160);
                foreach (var t in stats.GetComponentsInChildren<TextMeshProUGUI>(true)) t.fontSize = narrow ? 52 : 72;
                stats.GetComponent<HorizontalLayoutGroup>().spacing = narrow ? 24 : 32;
                foreach (var h in stats.GetComponentsInChildren<HorizontalLayoutGroup>(true)) if (h.transform != stats) h.spacing = narrow ? 8 : 12;
                if (!narrow) foreach (var t in stats.GetComponentsInChildren<TextMeshProUGUI>(true)) t.fontSize = 64;
                keep.Rect.parent.GetComponent<HorizontalLayoutGroup>().spacing = narrow ? 24 : 48;
                foreach (var b in new[] { keep, seeList, codeButton })
                {
                    b.Label.fontSize = narrow ? 48 : 52;
                    b.Rect.sizeDelta = new Vector2(Width(b, b != keep) - (narrow ? 56 : 0), 132);
                }
            }
            Ui.Size(stampRow, -1, size);
            foreach (var s in stamps) s.rectTransform.sizeDelta = new Vector2(size, size);
            for (var i = 0; i < lanterns.Count; i++)
            {
                var spot = LanternSpots[i];
                lanternHome[i] = new Vector2(spot.x * m.W, -spot.y);
                lanterns[i].At(new Vector2(0, 1), new Vector2(0.5f, 0.5f), lanternHome[i], new Vector2(spot.z, spot.z));
            }
        }

        public override void PlayOpen()
        {
            Group.alpha = 1;
            var reduced = Host.Options.ReducedMotion;
            Tween.Run(this, "scrim", 0.12f, t => Scrim.canvasRenderer.SetAlpha(t));
            if (reduced)
            {
                Tween.Run(this, "open", 0.12f, t => Group.alpha = t);
                foreach (var s in stamps) { s.rectTransform.localScale = Vector3.one; s.canvasRenderer.SetAlpha(1); }
                return;
            }
            var home = banner.anchoredPosition;
            Tween.Run(banner, "drop", 0.3f, t =>
            {
                var e = Tween.EaseOut(t);
                banner.anchoredPosition = home + new Vector2(0, 340 * (1 - e));
                bannerGroup.alpha = Mathf.Clamp01(t * 3f);
            });
            for (var i = 0; i < stamps.Count; i++)
            {
                var img = stamps[i];
                var delay = 0.3f + (Grand ? 0.13f : 0.15f) * i;
                var tilt = Tilt(i);
                img.canvasRenderer.SetAlpha(0);
                Tween.Run(img, "land", delay + 0.22f, t =>
                {
                    var local = Mathf.Clamp01((t * (delay + 0.22f) - delay) / 0.22f);
                    if (local <= 0) { img.canvasRenderer.SetAlpha(0); return; }
                    img.canvasRenderer.SetAlpha(1);
                    img.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, Tween.EaseOut(local));
                    var shake = local < 0.5f ? -3f : local < 1f ? 3f : 0f;
                    img.rectTransform.localEulerAngles = new Vector3(0, 0, tilt + shake);
                });
            }
        }

        void Update()
        {
            if (!IsOpen || Host == null || Host.Options.ReducedMotion) return;
            var dt = Time.unscaledDeltaTime;
            var h = Host.Metrics.H;
            for (var i = 0; i < lanterns.Count; i++)
            {
                var p = lanterns[i].anchoredPosition;
                p.y += 40f * dt;
                if (p.y > 100) p.y = -h - 100;
                p.x = lanternHome[i].x + Mathf.Sin(Time.unscaledTime * 0.8f + i) * 8f;
                lanterns[i].anchoredPosition = p;
            }
        }

        public override bool Back() => false;
    }
}

namespace Game.Market.Unity
{
    /// <summary>A district's finale card: "&lt;District&gt; complete!", its stamps and Keep wandering (once per district).</summary>
    public sealed class DistrictFinaleOverlay : FinaleOverlay
    {
        protected override bool Grand => false;

        public void ShowDistrict(string district) => District = district;
    }
}
