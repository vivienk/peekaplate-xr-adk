using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>First-time walking, interaction and camera hints.</summary>
    public sealed class HintPlate : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, walkDesk, walkTouch, interact, look, sit;
        TextMeshProUGUI walkTouchText, interactText, lookText, sitHelp;
        CanvasGroup group, sitGroup;
        public enum Kind { None, Walk, Interact, Look }
        public Kind Showing { get; private set; }
        float shown;

        public void Build(IMarketHost h, RectTransform parent)
        {
            host = h;
            root = Ui.Sliced(parent, "panels/panel_cloth", "Hint").rectTransform;
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(0.5f, 0);
            group = root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            var v = root.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(56, 56, 40, 48);
            v.spacing = 12;
            v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlHeight = v.childControlWidth = true;
            v.childForceExpandHeight = v.childForceExpandWidth = false;
            var fit = root.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            walkDesk = Ui.Rect("WalkKeys", root);
            var keys = Ui.Row(walkDesk, 16, TextAnchor.LowerCenter);
            KeyGrid(walkDesk, "W", "A", "S", "D");
            var or = Ui.Text(walkDesk, "or", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60);
            or.margin = new Vector4(0, 0, 0, 16);
            ArrowGrid(walkDesk);
            var line = Ui.Text(walkDesk.parent, "Walk. Or click the street to stroll there.", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "WalkText");
            line.textWrappingMode = TextWrappingModes.NoWrap;
            line.transform.SetParent(walkDesk.parent, false);
            walkDeskText = line;

            walkTouch = Ui.Rect("WalkTouch", root);
            Ui.Row(walkTouch, 0, TextAnchor.MiddleCenter);
            walkTouchText = Ui.Text(walkTouch, "Drag on the left to walk, or tap the street.", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60);
            walkTouchText.textWrappingMode = TextWrappingModes.NoWrap;

            interact = Ui.Rect("Interact", root);
            Ui.Row(interact, 0, TextAnchor.MiddleCenter);
            interactText = Ui.Text(interact, "Press E to look inside", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60);
            interactText.textWrappingMode = TextWrappingModes.NoWrap;

            look = Ui.Rect("Look", root);
            Ui.Row(look, 0, TextAnchor.MiddleCenter);
            lookText = Ui.Text(look, "", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60);
            lookText.textWrappingMode = TextWrappingModes.NoWrap;
            root.gameObject.SetActive(false);

            // The bench line shares the hint's spot.
            var sp = Ui.Sliced(parent, "panels/panel_cloth", "SitLine");
            sit = sp.rectTransform;
            sit.anchorMin = sit.anchorMax = Vector2.zero;
            sit.pivot = new Vector2(0.5f, 0);
            sitGroup = sit.gameObject.AddComponent<CanvasGroup>();
            sitGroup.blocksRaycasts = false;
            var sv = sit.gameObject.AddComponent<VerticalLayoutGroup>();
            sv.padding = new RectOffset(56, 56, 32, 44);
            sv.spacing = 4;
            sv.childAlignment = TextAnchor.MiddleCenter;
            sv.childControlHeight = sv.childControlWidth = true;
            sv.childForceExpandHeight = sv.childForceExpandWidth = false;
            var sf = sit.gameObject.AddComponent<ContentSizeFitter>();
            sf.horizontalFit = sf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Ui.Text(sit, "Listening to the rain…", true, 72, Palette.Ink, TextAlignmentOptions.Center, 68).textWrappingMode = TextWrappingModes.NoWrap;
            sitHelp = Ui.Text(sit, "Move to stand up", false, 48, Palette.InkSoft, TextAlignmentOptions.Center, 60);
            sitHelp.textWrappingMode = TextWrappingModes.NoWrap;
            sit.gameObject.SetActive(false);
        }

        TextMeshProUGUI walkDeskText;

        void KeyGrid(RectTransform parent, string up, string left, string down, string right)
        {
            var grid = Ui.Rect("Grid", parent);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(80, 80);
            g.spacing = new Vector2(8, 8);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            Ui.Size(grid, 256, 168);
            Ui.Rect("Gap", grid);
            Ui.KeyCap(grid, up);
            Ui.Rect("Gap", grid);
            Ui.KeyCap(grid, left);
            Ui.KeyCap(grid, down);
            Ui.KeyCap(grid, right);
        }

        void ArrowGrid(RectTransform parent)
        {
            var grid = Ui.Rect("Arrows", parent);
            var g = grid.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = new Vector2(80, 80);
            g.spacing = new Vector2(8, 8);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            Ui.Size(grid, 256, 168);
            Ui.Rect("Gap", grid);
            Ui.ArrowCap(grid, 90);
            Ui.Rect("Gap", grid);
            Ui.ArrowCap(grid, 180);
            Ui.ArrowCap(grid, -90);
            Ui.ArrowCap(grid, 0);
        }

        public void Show(Kind k)
        {
            Tween.Stop(this, "hide");
            Showing = k;
            shown = 0;
            root.gameObject.SetActive(k != Kind.None);
            group.alpha = 0;
        }

        public void Hide()
        {
            if (Showing == Kind.None) return;
            Showing = Kind.None;
            Tween.Run(this, "hide", 0.2f, t => group.alpha = 1 - t, () => { if (Showing == Kind.None) root.gameObject.SetActive(false); });
        }

        public void SetSitting(bool on)
        {
            sit.gameObject.SetActive(on);
            sitGroup.alpha = on ? 1 : 0;
        }

        public float ShownFor => shown;
        bool? lastTouch, lastHeadset, lastVr;
        /// <summary>First-time plates step aside while an overlay is open and come back when it closes.</summary>
        public bool Hidden;

        public void Tick(float dt)
        {
            var m = host.Metrics;
            var touch = host.TouchMode;
            var headset = host.HeadsetPointer;
            var vr = host.InVr;
            if (touch != lastTouch || headset != lastHeadset || vr != lastVr)
            {
                lastTouch = touch;
                lastHeadset = headset;
                lastVr = vr;
                walkTouchText.text = vr ? "Push the left stick to walk,\nor point at the street and pull the trigger to hop."
                    : headset ? "Point at the street and pull the trigger to walk." : "Drag on the left to walk, or tap the street.";
                sitHelp.text = touch ? "Touch the joystick to stand up" : vr ? "Push the left stick to stand up" : headset ? "Pull the trigger on the street to stand up" : "Move to stand up";
                interactText.text = touch ? "Tap Action to look inside" : vr ? "Press A to look inside,\nor point at it and pull the trigger" : headset ? "Point at it and pull the trigger to look inside" : "Press E or click it to look inside";
                lookText.text = touch ? "Drag or pinch on the right to look and zoom." : vr ? "Look around,\nor flick the right stick to turn." : headset ? "Hold the trigger and drag to look around." : "Drag to look (or I/J/K/L). Scroll to zoom.";
            }
            sit.anchoredPosition = new Vector2(m.W * 0.5f, m.SafeB + 32);
            if (Showing == Kind.None) return;
            if (Hidden)
            {
                group.alpha = 0;
                return;
            }
            shown += dt;
            if (group.alpha < 1) group.alpha = Mathf.Min(1, group.alpha + dt / 0.16f);
            var walk = Showing == Kind.Walk;
            Ui.SetActive(walkDesk, walk && !touch && !headset);
            Ui.SetActive(walkDeskText, walk && !touch && !headset);
            Ui.SetActive(walkTouch, walk && (touch || headset));
            Ui.SetActive(interact, Showing == Kind.Interact);
            Ui.SetActive(look, Showing == Kind.Look);
            var bottom = m.SafeB + 32;
            if (touch && m.Narrow) bottom = m.SafeB + 440;
            // In VR the street HUD rides low in the view; the first-moment plate sits near its top, just under the street.
            if (vr) bottom = m.H * 0.5f;
            root.anchoredPosition = new Vector2(m.W * 0.5f, bottom);
        }
    }
}
