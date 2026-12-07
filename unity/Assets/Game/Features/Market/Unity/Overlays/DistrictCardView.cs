using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The district title card shown over the night-ink fade during travel: rail + three cream flaps (1:6:1) with the signpost icons
    /// and the district name, and the position row "Rain Alley · Lantern Steps · Fogline Pier" with the current one in gold.
    /// </summary>
    public sealed class DistrictCardView : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, card;
        CanvasGroup group;
        TextMeshProUGUI nameText;
        readonly TextMeshProUGUI[] places = new TextMeshProUGUI[3];
        readonly Image[] marks = new Image[3];
        readonly Image[] markFills = new Image[3];
        bool showing;

        public void Build(IMarketHost h, RectTransform r)
        {
            host = h;
            root = r;
            card = Ui.Rect("Card", root);
            group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var flaps = Ui.Rect("Flaps", card);
            flaps.anchorMin = new Vector2(0, 1);
            flaps.anchorMax = new Vector2(1, 1);
            flaps.pivot = new Vector2(0.5f, 1);
            flaps.offsetMin = new Vector2(0, -16 - 240);
            flaps.offsetMax = new Vector2(0, -16);
            var row = Ui.Row(flaps, 8, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            RectTransform main = null;
            foreach (var wgt in new float[] { 1, 6, 1 })
            {
                var f = Ui.Sliced(flaps, "panels/flap_cream", "Flap");
                var le = f.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = wgt;
                le.preferredWidth = 0;
                if (wgt > 1) main = f.rectTransform;
            }
            var rail = Ui.Sliced(card, "panels/rail_wood", "Rail").rectTransform;
            rail.anchorMin = new Vector2(0, 1);
            rail.anchorMax = new Vector2(1, 1);
            rail.pivot = new Vector2(0.5f, 1);
            rail.offsetMin = new Vector2(-40, -32);
            rail.offsetMax = new Vector2(40, 0);

            var line = Ui.Rect("Line", main);
            line.Fill(24, 16, 24, 40);
            Ui.Row(line, 32, TextAnchor.MiddleCenter);
            Ui.Size(Ui.Icon(line, "signpost", Palette.Ink, 96), 96, 96);
            nameText = Ui.Text(line, "Lantern Steps", true, 176, Palette.Ink, TextAlignmentOptions.Center, 150, "Name");
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            Ui.Size(Ui.Icon(line, "signpost", Palette.Ink, 96), 96, 96);

            var pos = Ui.Rect("Places", card);
            pos.anchorMin = new Vector2(0, 1);
            pos.anchorMax = new Vector2(1, 1);
            pos.pivot = new Vector2(0.5f, 1);
            pos.offsetMin = new Vector2(0, -16 - 240 - 48 - 64);
            pos.offsetMax = new Vector2(0, -16 - 240 - 48);
            Ui.Row(pos, 24, TextAnchor.MiddleCenter);
            for (var i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    var dot = Ui.Text(pos, "·", false, 52, Palette.CardDim, TextAlignmentOptions.Center, 60, "Dot");
                    dot.textWrappingMode = TextWrappingModes.NoWrap;
                }
                var box = Ui.Rect("Place" + i, pos);
                Ui.Row(box, 16, TextAnchor.MiddleCenter);
                marks[i] = Ui.Solid(box, Palette.CardDim, "Mark");
                Ui.Size(marks[i], 24, 24);
                markFills[i] = Ui.Solid(marks[i].rectTransform, Palette.Night, "Hole");
                markFills[i].rectTransform.Fill(4, 4, 4, 4);
                places[i] = Ui.Text(box, MarketDistricts.Names[i], false, 52, Palette.CardDim, TextAlignmentOptions.Left, 60, "Name");
                places[i].textWrappingMode = TextWrappingModes.NoWrap;
            }
            group.alpha = 0;
            root.gameObject.SetActive(false);
            Relayout();
        }

        public void Relayout()
        {
            var m = host.Metrics;
            var w = Mathf.Min(1560, m.SafeWidth);
            card.At(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(m.SafeCenterX, 40), new Vector2(w, 16 + 240 + 48 + 64));
        }

        /// <summary>Shows the card for a district (flaps drop 24 → 0 and fade in over 160 ms; fade only with Reduced motion).</summary>
        public void Show(int district)
        {
            showing = true;
            root.gameObject.SetActive(true);
            nameText.text = MarketDistricts.Names[district];
            for (var i = 0; i < 3; i++)
            {
                var on = i == district;
                places[i].color = on ? Palette.Gold : Palette.CardDim;
                marks[i].color = on ? Palette.Gold : Palette.CardDim;
                markFills[i].enabled = !on;
            }
            Relayout();
            var home = card.anchoredPosition;
            var reduced = host.Options.ReducedMotion;
            Tween.Run(this, "card", 0.16f, t =>
            {
                group.alpha = t;
                card.anchoredPosition = home + new Vector2(0, reduced ? 0 : 24 * (1 - Tween.EaseOut(t)));
            });
        }

        public void Hide()
        {
            if (!showing) return;
            showing = false;
            Tween.Run(this, "card", 0.16f, t => group.alpha = 1 - t, () => { if (!showing) root.gameObject.SetActive(false); });
        }
    }
}
