using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// The title card over the gate: the orange noren banner, "Start" and "Continue with code" and, on desktop, the
    /// [Enter] "Start a new market" hint. The director routes keys to <see cref="Navigate"/> and <see cref="Submit"/>.
    /// </summary>
    public sealed class TitleCardView : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, banner, plate;
        CanvasGroup group;
        UiButton startButton, continueButton, vrButton;
        int focusIndex;
        bool touch, headset, hiding;

        /// <summary>Raised when "Start" is pressed (click, tap or <see cref="Submit"/>).</summary>
        public System.Action StartPressed;
        /// <summary>Raised when "Continue with code" is pressed.</summary>
        public System.Action ContinuePressed;
        /// <summary>Raised when "Enter VR" is pressed (shown only where a headset can run the market).</summary>
        public System.Action VrPressed;

        public void Build(IMarketHost host, RectTransform root)
        {
            this.host = host;
            this.root = root;
            group = Ui.GetOrAdd<CanvasGroup>(root.gameObject);

            // Scrim gradient 15% → 55% night-ink (alpha raised for Linear blending).
            var tex = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (var y = 0; y < 32; y++)
            {
                var a = Mathf.Lerp(0.55f, 0.15f, y / 31f); // texture row 0 is the bottom
                a = 1f - Mathf.Pow(1f - a, 2.2f);
                tex.SetPixel(0, y, new Color(Palette.Night.r, Palette.Night.g, Palette.Night.b, a));
            }
            tex.Apply();
            var scrimGo = Ui.Rect("Scrim", root).Fill();
            var raw = scrimGo.gameObject.AddComponent<RawImage>();
            raw.texture = tex;
            raw.raycastTarget = false;

            // Banner: rail + three orange flaps (1:6:1 as the title target measures, 364 tall).
            banner = Ui.Rect("Banner", root);
            var flaps = Ui.Rect("Flaps", banner);
            flaps.anchorMin = new Vector2(0, 1);
            flaps.anchorMax = new Vector2(1, 1);
            flaps.pivot = new Vector2(0.5f, 1);
            flaps.offsetMin = new Vector2(0, -24 - 364);
            flaps.offsetMax = new Vector2(0, -24);
            var row = Ui.Row(flaps, 8, TextAnchor.UpperLeft);
            row.childForceExpandHeight = true;
            foreach (var w in new[] { 1f, 6f, 1f })
            {
                var f = Ui.Sliced(flaps, "panels/flap_red", "Flap");
                var le = f.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = w;
                le.preferredWidth = 0;
            }
            var rail = Ui.Sliced(banner, "panels/rail_wood", "Rail").rectTransform;
            rail.anchorMin = new Vector2(0, 1);
            rail.anchorMax = new Vector2(1, 1);
            rail.pivot = new Vector2(0.5f, 1);
            rail.offsetMin = new Vector2(-40, -32);
            rail.offsetMax = new Vector2(40, 0);

            var title = Ui.Text(banner, "Peekaplate", true, 224, Palette.Ink, TextAlignmentOptions.Center, 200, "Title");
            titleText = title;
            Band(title.rectTransform, 48, 200);
            title.textWrappingMode = TextWrappingModes.NoWrap;
            var sub = Ui.Text(banner, "Neon Rain Market", true, 112, Palette.Ink, TextAlignmentOptions.Center, 112, "Subtitle");
            Band(sub.rectTransform, 232, 112);
            sub.textWrappingMode = TextWrappingModes.NoWrap;

            // Start / Continue with code, and the desktop hint plate under them.
            startButton = UiButton.Create(root, "Start", ButtonSkin.Primary);
            startButton.WithLabel("Start", "tap");
            startButton.OnClick = () => { focusIndex = 0; Refocus(); StartPressed?.Invoke(); };
            continueButton = UiButton.Create(root, "Continue with code");
            continueButton.WithLabel("Continue with code", "code");
            continueButton.OnClick = () => { focusIndex = 1; Refocus(); ContinuePressed?.Invoke(); };

            vrButton = UiButton.Create(root, "Enter VR");
            vrButton.WithLabel("Enter VR", "headset");
            vrButton.OnClick = () => VrPressed?.Invoke();
            vrButton.gameObject.SetActive(false);

            var plateImg = Ui.Sliced(root, "panels/panel_cloth", "Hint");
            plate = plateImg.rectTransform;
            var h = Ui.Row(plate, 24, TextAnchor.MiddleCenter);
            h.padding = new RectOffset(40, 48, 20, 32);
            var fit = plate.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Ui.KeyCap(plate, "Enter");
            var hint = Ui.Text(plate, "Start a new market", false, 48, Palette.Ink, TextAlignmentOptions.Left, 56, "Hint");
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            touch = host.TouchMode;
            ApplyMode(true);
            Relayout();
        }

        static void Band(RectTransform rt, float top, float height)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(-200, -top - height);
            rt.offsetMax = new Vector2(200, -top);
        }

        public void Show()
        {
            hiding = false;
            Tween.Stop(this, "fade");
            root.gameObject.SetActive(true);
            group.alpha = 1;
            focusIndex = 0;
            ApplyMode(true);
            Relayout();
        }

        /// <summary>Fades the card out over 300 ms.</summary>
        public void Hide()
        {
            if (hiding || !root.gameObject.activeSelf) return;
            hiding = true;
            Tween.Run(this, "fade", 0.3f, t => group.alpha = 1 - t, () =>
            {
                hiding = false;
                root.gameObject.SetActive(false);
            });
        }

        TextMeshProUGUI titleText;

        public void Relayout()
        {
            if (host == null) return;
            var m = host.Metrics;
            var w = Mathf.Min(1500, m.SafeWidth);
            banner.At(new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(m.SafeCenterX, -64), new Vector2(w, 24 + 364));
            // Narrow screens: the title steps down so it stays inside the main flap.
            if (titleText != null) titleText.fontSize = w < 1400 ? 192 : 224;
            var cx = m.SafeCenterX - m.W * 0.5f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(plate);
            var hintH = touch ? 0f : plate.sizeDelta.y;
            // Enter VR (only where a headset can run the market) follows Continue with code: a third stub in the row when
            // it fits, else on the row below beside the [Enter] slip.
            const float startW = 420, continueW = 620, gap = 48, vrW = 420;
            var vr = vrButton.gameObject.activeSelf;
            var inRow = vr && startW + continueW + vrW + 2 * gap <= m.SafeWidth - 96;
            var below = vr && !inRow;
            var plateW = plate.sizeDelta.x;
            var plateX = below ? cx - (vrW + gap) * 0.5f : cx;
            plate.At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(plateX, m.SafeB + 96), plate.sizeDelta);
            // Bottom of the buttons: safeB + 96 + hint height + 24 (no hint on touch).
            var bottom = m.SafeB + 96 + (touch ? 0f : hintH + 24);
            if (below && touch) bottom += 132 + 24;
            var rowW = startW + gap + continueW + (inRow ? gap + vrW : 0f);
            var left = cx - rowW * 0.5f;
            startButton.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(left, bottom), new Vector2(startW, 132));
            continueButton.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(left + startW + gap, bottom), new Vector2(continueW, 132));
            if (inRow)
                vrButton.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(left + startW + continueW + 2 * gap, bottom), new Vector2(vrW, 132));
            else if (touch)
                vrButton.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(cx - vrW * 0.5f, m.SafeB + 96), new Vector2(vrW, 132));
            else
                vrButton.Rect.At(new Vector2(0.5f, 0), new Vector2(0, 0), new Vector2(plateX + plateW * 0.5f + gap, m.SafeB + 96 + (hintH - 132) * 0.5f), new Vector2(vrW, 132));
        }

        /// <summary>A VR controller's ray resting on Start or Continue with code gives it the focus mark.</summary>
        public void FocusButton(UiButton b)
        {
            var next = b == startButton ? 0 : b == continueButton ? 1 : focusIndex;
            if (next == focusIndex) return;
            focusIndex = next;
            Refocus();
        }

        /// <summary>←/→ moves the keyboard focus between Start and Continue with code.</summary>
        public void Navigate(int dx)
        {
            if (dx == 0) return;
            var next = dx > 0 ? 1 : 0;
            if (next == focusIndex) return;
            focusIndex = next;
            host.Audio.Ui("sfx-ui-move");
            Refocus();
        }

        /// <summary>Enter / E / Space: presses the focused button.</summary>
        public void Submit() => (focusIndex == 0 ? startButton : continueButton).Press();

        /// <summary>Which button has the keyboard focus (0 = Start, 1 = Continue with code).</summary>
        public int FocusIndex => focusIndex;

        void Refocus()
        {
            startButton.SetFocused(!touch && focusIndex == 0);
            continueButton.SetFocused(!touch && focusIndex == 1);
        }

        void ApplyMode(bool force = false)
        {
            var t = host.TouchMode;
            var h = host.HeadsetPointer;
            if (t == touch && h == headset && !force) return;
            // A first touch on Start switches to the touch layout only once it lifts, so that touch still presses Start.
            if (!force && PointerHeld()) heldUntil = Time.frameCount + 2;
            if (!force && Time.frameCount <= heldUntil) return;
            touch = t;
            headset = h;
            // The [Enter] hint is for keyboards only; touch and headset players press the buttons.
            plate.gameObject.SetActive(!t && !h);
            Refocus();
            Relayout();
        }

        int heldUntil = -1;

        static bool PointerHeld() =>
            (UnityEngine.InputSystem.Touchscreen.current != null && UnityEngine.InputSystem.Touchscreen.current.primaryTouch.press.isPressed) ||
            (UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed);

        void Update()
        {
            if (host == null || root == null || !root.gameObject.activeInHierarchy) return;
            ApplyMode();
            var vr = host.VrAvailable && !host.InVr;
            if (vrButton.gameObject.activeSelf != vr)
            {
                vrButton.gameObject.SetActive(vr);
                Relayout();
            }
        }
    }
}
