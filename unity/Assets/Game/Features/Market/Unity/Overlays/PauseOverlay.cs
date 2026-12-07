using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>Pause: Resume, Passport, Tasting List; Controls, Market code, Restart market (with a confirm); Sound, Music, Reduced motion.</summary>
    public sealed class PauseOverlay : Overlay
    {
        protected override float ScrimAlpha => 0.83f;

        UiButton resume, passport, tasting, controls, code, sound, music, motion, restart;
        UiButton vr, recenter, seated;
        RectTransform cols, controlsHost, guide, titleBox;
        TextMeshProUGUI title;
        Image titleIcon;
        UiButton back;
        bool showingControls;

        // Restart confirm.
        RectTransform confirm, confirmPanel;
        UiButton keepPlaying, restartConfirm;
        readonly FocusGroup confirmFocus = new FocusGroup();
        bool showingConfirm;

        protected override void Build()
        {
            PanelCap = 1680;
            PanelHeight = 712;
            BuildFrame("cream", new float[] { 6, 1, 1 }, closeButton: false);
            var h = HeaderTitle(Art.Icon("pause"), 96, "Paused", null, Palette.Ink, 48, Palette.Ink);
            title = h.title;
            titleIcon = h.icon;
            titleBox = (RectTransform)title.transform.parent.parent;

            back = UiButton.Create(Panel, "Back");
            back.Rect.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -48), new Vector2(132, 132));
            back.WithLabel(null, "back");
            back.OnClick = LeaveControls;
            back.gameObject.SetActive(false);

            cols = Ui.Rect("Columns", Panel).Fill();
            resume = Btn("Resume", null, ButtonSkin.Primary, null, () => { Host.Audio.Ui("sfx-ui-select"); Host.CloseTop(); });
            passport = Btn("Passport", "passport", ButtonSkin.Normal, "", () => { Host.Audio.Ui("sfx-ui-select"); Host.Open(OverlayId.Passport); });
            tasting = Btn("Tasting List", "heart", ButtonSkin.Normal, "", () => { Host.Audio.Ui("sfx-ui-select"); Host.Open(OverlayId.Tasting); });
            tasting.IconImage.color = Palette.Red;
            Ui.InkOutline(tasting.IconImage);
            controls = Btn("Controls", "book", ButtonSkin.Normal, null, ShowControls);
            code = Btn("Market code", "code", ButtonSkin.Normal, null, () => { Host.Audio.Ui("sfx-ui-select"); Host.Open(OverlayId.MarketCode, true); });
            sound = Btn("Sound", "sound", ButtonSkin.Normal, "On", () => { Host.Options.Sound = !Host.Options.Sound; Toggled(); });
            music = Btn("Music", "music", ButtonSkin.Normal, "On", () => { Host.Options.Music = !Host.Options.Music; Toggled(); });
            motion = Btn("Reduced motion", "motion", ButtonSkin.Normal, "Off", () =>
            {
                Host.Options.ReducedMotion = !Host.Options.ReducedMotion;
                UiSettings.ReducedMotion = Host.Options.ReducedMotion;
                Toggled();
            });
            vr = Btn("Enter VR", "headset", ButtonSkin.Normal, null, () => Host.ToggleVr());
            recenter = Btn("Recenter view", "orbit", ButtonSkin.Normal, null, () => { Host.RecenterVr(); Host.CloseTop(); });
            seated = Btn("Seated play", "person", ButtonSkin.Normal, "Off", () => { Host.SetSeated(!Host.Options.Seated); Toggled(); });
            restart = Btn("Restart market", "restart", ButtonSkin.Normal, null, ShowConfirm);
            restart.Label.color = Palette.OrangeDeep;
            restart.IconImage.color = Palette.OrangeDeep;

            controlsHost = Ui.Rect("ControlsHost", Panel).Fill();
            Header.SetAsLastSibling();
            back.transform.SetAsLastSibling();

            BuildConfirm();
        }

        UiButton Btn(string label, string icon, ButtonSkin skin, string value, System.Action click)
        {
            var b = UiButton.Create(cols, label, skin);
            b.WithLabel(label, icon);
            if (value != null)
            {
                b.WithValue(value);
                b.Content.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(20, 24, 0, 0);
                // The long toggle label steps down so its icon and value keep their gaps in a third-width column.
                if (label == "Reduced motion") b.Label.fontSize = 44;
            }
            else if (icon != null)
            {
                var row = b.Content.GetComponent<HorizontalLayoutGroup>();
                row.childAlignment = TextAnchor.MiddleLeft;
                row.padding = new RectOffset(28, 28, 0, 0);
            }
            b.OnClick = click;
            return b;
        }

        void BuildConfirm()
        {
            confirm = Ui.Rect("Confirm", Root).Fill();
            var scrim = Ui.Solid(confirm, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, 0.78f), "Scrim");
            scrim.rectTransform.Fill();
            scrim.raycastTarget = true;
            var panelImg = Ui.Sliced(confirm, "panels/panel_cloth", "Panel");
            panelImg.raycastTarget = true;
            confirmPanel = panelImg.rectTransform;
            var v = confirmPanel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(72, 72, 56, 64);
            v.spacing = 24;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            var fit = confirmPanel.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Ui.Text(confirmPanel, "Restart the market?", true, 96, Palette.Ink, TextAlignmentOptions.Center, 88, "H1");
            Ui.Text(confirmPanel, "Your stamps, hidden finds, saved dishes, outfit and order tray will be cleared. Your old Market code still works.", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "Body");
            var row = Ui.Rect("Buttons", confirmPanel);
            var hl = Ui.Row(row, 48, TextAnchor.MiddleCenter);
            hl.childControlWidth = false;
            hl.childControlHeight = false;
            Ui.Size(row, -1, 132);
            keepPlaying = UiButton.Create(row, "Keep playing");
            keepPlaying.WithLabel("Keep playing");
            keepPlaying.Rect.sizeDelta = new Vector2(Width(keepPlaying, false, 32), 132);
            keepPlaying.OnClick = HideConfirm;
            restartConfirm = UiButton.Create(row, "Restart", ButtonSkin.Primary);
            restartConfirm.WithLabel("Restart", "restart");
            restartConfirm.Rect.sizeDelta = new Vector2(Width(restartConfirm, true, 32), 132);
            restartConfirm.OnClick = () => { Host.Audio.Ui("sfx-ui-select"); HideConfirmNow(); Host.RestartMarket(); };
            confirmFocus.Add(keepPlaying);
            confirmFocus.Add(restartConfirm);
            confirm.gameObject.SetActive(false);
        }

        static float Width(UiButton b, bool icon, float pad) =>
            Mathf.Ceil(b.Label.GetPreferredValues(b.Label.text).x + (icon ? 64 : 0) + 2 * pad + 40);

        public override void OnOpen()
        {
            Focus.ShowRing = !Host.TouchMode;
            confirmFocus.ShowRing = !Host.TouchMode;
            HideConfirmNow();
            SetControls(false);
            shownVr = Host.InVr;
            shownRow = VrRow;
            Refresh();
            Focus.Clear();
            foreach (var b in Order()) Focus.Add(b);
            Focus.Set(resume);
        }

        bool? shownVr, shownRow;

        /// <summary>Entering or leaving VR from here (or the browser saying VR can run) re-lays the VR row.</summary>
        public override void Tick(float dt)
        {
            if (shownVr == Host.InVr && shownRow == VrRow) return;
            shownVr = Host.InVr;
            shownRow = VrRow;
            Refresh();
            Relayout();
            if (showingControls || showingConfirm) return;
            Focus.Clear();
            foreach (var b in Order()) Focus.Add(b);
            Focus.Set(resume);
        }

        /// <summary>The VR row shows where a headset can run the market; Recenter and Seated play only matter in VR.</summary>
        bool VrRow => Host.VrAvailable || Host.InVr;
        bool VrExtras => Host.InVr && !Host.Metrics.Narrow;

        /// <summary>Focus order: down each column, then the next.</summary>
        UiButton[] Order()
        {
            var list = new System.Collections.Generic.List<UiButton>(Host.Metrics.Narrow
                ? new[] { resume, passport, tasting, controls, code, sound, music, motion, restart }
                : new[] { resume, passport, tasting, controls, code, restart, sound, music, motion });
            if (VrRow) list.Add(vr);
            if (VrExtras) { list.Add(recenter); list.Add(seated); }
            return list.ToArray();
        }

        void Refresh()
        {
            passport.Value.text = Host.Progress.Stamps.Count + "/" + Host.Catalog.Restaurants.Count;
            tasting.Value.text = Host.Progress.Tasting.Count.ToString();
            sound.Value.text = Host.Options.Sound ? "On" : "Off";
            music.Value.text = Host.Options.Music ? "On" : "Off";
            motion.Value.text = Host.Options.ReducedMotion ? "On" : "Off";
            seated.Value.text = Host.Options.Seated ? "On" : "Off";
            vr.Label.text = !Host.InVr ? "Enter VR" : Host.VrCanLeave ? "Exit VR" : "Quit";
            vr.gameObject.SetActive(VrRow);
            recenter.gameObject.SetActive(VrExtras);
            seated.gameObject.SetActive(VrExtras);
        }

        void Toggled()
        {
            Host.Audio.Ui("sfx-ui-select");
            Refresh();
        }

        public override void Relayout()
        {
            base.Relayout();
            var w = Host.Metrics.PanelWidth(PanelCap);
            if (Host.Metrics.Narrow)
            {
                // 4:3: two columns (gap 48 × 16).
                if (!showingControls && PanelHeight != 968) { PanelHeight = 968; base.Relayout(); }
                var colW = (w - 144 - 48) / 2f;
                UiButton[] left = { resume, passport, tasting, controls, code };
                UiButton[] right = { sound, music, motion, restart, vr };
                for (var i = 0; i < left.Length; i++) left[i].Rect.TopLeft(72, 228 + i * 148, colW, 132);
                for (var i = 0; i < right.Length; i++) right[i].Rect.TopLeft(72 + colW + 48, 228 + i * 148, colW, 132);
            }
            else
            {
                var height = VrRow ? 868 : 712;
                if (!showingControls && PanelHeight != height) { PanelHeight = height; base.Relayout(); }
                var colW = (w - 144 - 2 * 48) / 3f;
                UiButton[][] columns = { new[] { resume, passport, tasting, vr }, new[] { controls, code, restart, recenter }, new[] { sound, music, motion, seated } };
                for (var c = 0; c < 3; c++)
                    for (var i = 0; i < 4; i++)
                        columns[c][i].Rect.TopLeft(72 + c * (colW + 48), 228 + i * 156, colW, 132);
            }
            var cw = Mathf.Min(1000, Host.Metrics.W - 96);
            confirmPanel.At(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -300), new Vector2(cw, confirmPanel.sizeDelta.y));
        }

        // ---------- controls sub-view ----------

        void ShowControls()
        {
            Host.Audio.Ui("sfx-ui-select");
            SetControls(true);
            Focus.Clear();
            Focus.Add(back);
            Focus.Set(back);
        }

        void LeaveControls()
        {
            Host.Audio.Ui("sfx-ui-back");
            SetControls(false);
            Focus.Clear();
            foreach (var b in Order()) Focus.Add(b);
            Focus.Set(controls);
        }

        void SetControls(bool on)
        {
            showingControls = on;
            cols.gameObject.SetActive(!on);
            back.gameObject.SetActive(on);
            if (guide != null) Destroy(guide.gameObject);
            guide = on ? ControlsGuide.Build(controlsHost, Host) : null;
            title.text = on ? "Controls" : "Paused";
            titleIcon.sprite = Art.Icon(on ? "book" : "pause");
            titleBox.offsetMin = new Vector2(on ? 184 : 48, titleBox.offsetMin.y);
            PanelCap = 1680;
            PanelHeight = on ? 968 : Host.Metrics.Narrow ? 968 : VrRow ? 868 : 712;
            Relayout();
        }

        // ---------- confirm ----------

        void ShowConfirm()
        {
            Host.Audio.Ui("sfx-ui-select");
            showingConfirm = true;
            confirm.gameObject.SetActive(true);
            confirm.SetAsLastSibling();
            Relayout();
            confirmFocus.Set(keepPlaying);
            var g = Ui.GetOrAdd<CanvasGroup>(confirm);
            Tween.Run(confirm, "fade", 0.12f, t => g.alpha = t);
        }

        void HideConfirm()
        {
            Host.Audio.Ui("sfx-ui-back");
            HideConfirmNow();
            Focus.Set(restart);
        }

        void HideConfirmNow()
        {
            showingConfirm = false;
            if (confirm != null) confirm.gameObject.SetActive(false);
        }

        // ---------- input routing ----------

        public override void Navigate(Vector2Int dir)
        {
            if (showingControls && dir.y != 0) { ControlsGuide.Scroll(guide, dir.y); return; }
            if (showingConfirm)
            {
                if (confirmFocus.Move(dir)) Host.Audio.Ui("sfx-ui-move");
                return;
            }
            base.Navigate(dir);
        }

        public override void Submit()
        {
            if (showingConfirm) { confirmFocus.Submit(); return; }
            base.Submit();
        }

        public override bool Back()
        {
            if (showingConfirm) { HideConfirm(); return true; }
            if (showingControls) { LeaveControls(); return true; }
            return false;
        }

        public override void OnClosed()
        {
            HideConfirmNow();
            if (showingControls) SetControls(false);
        }
    }
}
