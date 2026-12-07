using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>Market code: the live 18-character code in three plates to write down, a summary and Done (opened from Passport, Pause or the Grand finale).</summary>
    public sealed class MarketCodeOverlay : Overlay
    {
        readonly TextMeshProUGUI[] groups = new TextMeshProUGUI[3];
        readonly TextMeshProUGUI[] dashes = new TextMeshProUGUI[2];
        RectTransform codeRow, body;
        TextMeshProUGUI summary;
        UiButton done;

        protected override void Build()
        {
            PanelCap = 1480;
            PanelHeight = 760;
            BuildFrame("cream", null, closeButton: false);
            HeaderTitle(Art.Icon("code"), 96, "Market code", null, Palette.Ink, 48, Palette.Ink);

            body = Ui.Rect("Body", Panel);
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = new Vector2(1, 1);
            body.pivot = new Vector2(0.5f, 1);
            body.offsetMin = new Vector2(48, -760);
            body.offsetMax = new Vector2(-48, -224);
            var v = body.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = v.childForceExpandHeight = false;
            v.spacing = 0;

            codeRow = Ui.Rect("Code", body);
            var row = Ui.Row(codeRow, 24, TextAnchor.MiddleCenter);
            for (var i = 0; i < 3; i++)
            {
                if (i > 0)
                {
                    dashes[i - 1] = Ui.Text(codeRow, "-", true, 96, Palette.Ink, TextAlignmentOptions.Center, 88, "Dash");
                    dashes[i - 1].textWrappingMode = TextWrappingModes.NoWrap;
                }
                var border = Ui.Solid(codeRow, Palette.Ink, "Plate" + i).rectTransform;
                var hl = border.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.padding = new RectOffset(28, 28, 20, 20); // 4 ink border + 24 padding
                hl.childAlignment = TextAnchor.MiddleCenter;
                hl.childControlWidth = hl.childControlHeight = true;
                hl.childForceExpandWidth = hl.childForceExpandHeight = false;
                var fill = Ui.Solid(border, Palette.CreamShade, "Fill").rectTransform;
                var ignore = fill.gameObject.AddComponent<LayoutElement>();
                ignore.ignoreLayout = true;
                fill.Fill(4, 4, 4, 4);
                var t = Ui.Text(border, "000000", true, 120, Palette.Ink, TextAlignmentOptions.Center, 108, "Chars");
                t.textWrappingMode = TextWrappingModes.NoWrap;
                t.characterSpacing = 8f / t.fontSize * 100f; // 8 units in TMP em/100 units
                groups[i] = t;
            }
            Gap(32);
            var note = Ui.Text(body, "Write this down. Enter it at the title screen next time to continue.", false, 52, Palette.Ink,
                TextAlignmentOptions.Center, 60, "Note");
            Ui.Size(note, 1100, -1);
            Gap(16);
            summary = Ui.Text(body, "", false, 48, Palette.InkSoft, TextAlignmentOptions.Center, 56, "Summary");
            Gap(28);
            var doneHolder = Ui.Rect("DoneRow", body);
            Ui.Size(doneHolder, 360, 132);
            done = UiButton.Create(doneHolder, "Done", ButtonSkin.Primary);
            done.WithLabel("Done");
            done.Rect.Fill();
            done.OnClick = () => Host.CloseTop();

            Header.SetAsLastSibling();
        }

        void Gap(float h)
        {
            var g = Ui.Rect("Gap", body);
            Ui.Size(g, -1, h);
        }

        public override void OnOpen()
        {
            Focus.ShowRing = !Host.TouchMode;
            // Always the current progress.
            var parts = Host.CurrentMarketCode().Split('-');
            for (var i = 0; i < 3; i++) groups[i].text = i < parts.Length ? parts[i] : "";
            var p = Host.Progress;
            var orders = p.OrdersPlaced > 9 ? "9+" : p.OrdersPlaced.ToString();
            summary.text = "Stamps " + p.Stamps.Count + "/" + Host.Catalog.Restaurants.Count + " · Finds " + p.Finds.Count + "/" +
                           Logic.MarketProgress.FindTotal + " · Orders " + orders;
            Focus.Clear();
            Focus.Add(done);
            Focus.Set(done);
        }

        public override void Relayout()
        {
            base.Relayout();
            // The panel hangs lower than the others: rail at 144, panel top 160.
            Hang.anchoredPosition = new Vector2(Host.Metrics.SafeCenterX, -144);
            var narrow = Host.Metrics.Narrow;
            foreach (var g in groups) g.fontSize = narrow ? 96 : 120;
            foreach (var d in dashes) d.fontSize = narrow ? 80 : 96;
        }

        /// <summary>Esc = Done.</summary>
        public override bool Back() => false;
    }
}
