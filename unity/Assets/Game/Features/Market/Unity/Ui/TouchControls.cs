using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>Floating joystick, Action button and its "can interact" halo, shown only after touch input.</summary>
    public sealed class TouchControls : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, stick, knob, action, halo, ghost, ghostLabel;
        Image actionImg;
        Sprite actionUp, actionDown;
        Vector2 stickCenter; // canvas units
        public Vector2 Value { get; private set; }
        public bool StickHeld { get; private set; }
        public System.Action ActionPressed;
        public bool ShowGhost;
        public bool CanInteract;
        bool visible = true;

        public RectTransform ActionRect => action;

        public void Build(IMarketHost h, RectTransform parent)
        {
            host = h;
            root = Ui.Rect("Touch", parent).Fill();
            stick = Ui.Image(root, host.Art.Ui("touch/joystick_base"), "Stick").rectTransform;
            stick.anchorMin = stick.anchorMax = Vector2.zero;
            stick.sizeDelta = new Vector2(244, 244);
            knob = Ui.Image(stick, host.Art.Ui("touch/joystick_knob"), "Knob").rectTransform;
            knob.sizeDelta = new Vector2(92, 96);
            knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0.5f);
            stick.gameObject.SetActive(false);

            ghost = Ui.Image(root, host.Art.Ui("touch/joystick_base"), "Ghost").rectTransform;
            ghost.anchorMin = ghost.anchorMax = Vector2.zero;
            ghost.sizeDelta = new Vector2(244, 244);
            ghost.GetComponent<Image>().color = new Color(1, 1, 1, 0.85f);
            var gk = Ui.Image(ghost, host.Art.Ui("touch/joystick_knob"), "Knob").rectTransform;
            gk.sizeDelta = new Vector2(92, 96);
            gk.anchorMin = gk.anchorMax = new Vector2(0.5f, 0.5f);
            var plate = Ui.Sliced(root, "panels/panel_cloth", "DragHere");
            ghostLabel = plate.rectTransform;
            ghostLabel.anchorMin = ghostLabel.anchorMax = Vector2.zero;
            ghostLabel.pivot = new Vector2(0.5f, 0);
            var row = Ui.Row(ghostLabel, 0, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(48, 48, 20, 32);
            Ui.Text(ghostLabel, "Drag here", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60).textWrappingMode = TextWrappingModes.NoWrap;
            var f = ghostLabel.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var btn = UiButton.Create(root, "Action", ButtonSkin.Plain);
            btn.Focusable = false;
            action = btn.Rect;
            halo = Ui.Image(action, host.Art.Ui("touch/press_halo"), "Halo").rectTransform;
            halo.anchorMin = halo.anchorMax = new Vector2(0.5f, 0.5f);
            halo.sizeDelta = new Vector2(204, 204);
            halo.anchoredPosition = new Vector2(0, 4);
            actionUp = host.Art.Ui("touch/btn_action");
            actionDown = host.Art.Ui("touch/btn_action_pressed");
            actionImg = Ui.Image(action, actionUp, "Disc");
            actionImg.rectTransform.Fill();
            var icon = Ui.Icon(actionImg.rectTransform, "tap", Palette.Ink, 96);
            icon.rectTransform.TopLeft(30, 30, 96, 96);
            var press = action.gameObject.AddComponent<PressRelay>();
            press.Down = () => { actionImg.sprite = actionDown; actionImg.rectTransform.sizeDelta = Vector2.zero; };
            press.Up = inside =>
            {
                actionImg.sprite = actionUp;
                if (inside) ActionPressed?.Invoke();
            };
            Relayout();
        }

        public void Relayout()
        {
            var m = host.Metrics;
            action.At(Vector2.right, new Vector2(1, 0), new Vector2(-(m.SafeR + 64), m.SafeB + 56), new Vector2(156, 164));
            ghost.anchoredPosition = new Vector2(m.SafeL + 80 + 122, m.SafeB + 40 + 122);
            ghostLabel.anchoredPosition = new Vector2(m.SafeL + 202, m.SafeB + 300);
        }

        public void SetVisible(bool on)
        {
            visible = on;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (!on) EndStick();
        }

        Vector2 ToCanvas(Vector2 screen) => screen * (host.Metrics.H / Mathf.Max(1, UiScreen.Height));

        public void BeginStick(Vector2 screen)
        {
            var p = ToCanvas(screen);
            var m = host.Metrics;
            p.x = Mathf.Clamp(p.x, 122 + 8, m.W - 122);
            p.y = Mathf.Clamp(p.y, 122 + 8, m.H - 122);
            stickCenter = p;
            stick.anchoredPosition = p;
            knob.anchoredPosition = Vector2.zero;
            stick.gameObject.SetActive(true);
            StickHeld = true;
            Value = Vector2.zero;
            DragStick(screen);
        }

        public void DragStick(Vector2 screen)
        {
            if (!StickHeld) return;
            var d = ToCanvas(screen) - stickCenter;
            const float radius = 122f;
            var r = d.magnitude / radius;
            var k = Mathf.Clamp01((r - 0.12f) / (0.6f - 0.12f));
            Value = r > 0.0001f ? d.normalized * k : Vector2.zero;
            knob.anchoredPosition = Vector2.ClampMagnitude(d, radius * 0.6f);
        }

        public void EndStick()
        {
            StickHeld = false;
            Value = Vector2.zero;
            if (stick != null) stick.gameObject.SetActive(false);
        }

        public void Tick()
        {
            if (!visible) return;
            var g = ShowGhost && !StickHeld;
            if (ghost.gameObject.activeSelf != g) { ghost.gameObject.SetActive(g); ghostLabel.gameObject.SetActive(g); }
            halo.gameObject.SetActive(CanInteract);
            if (CanInteract)
            {
                var s = host.Options.ReducedMotion ? 1f : 1f + 0.03f * (1 - Mathf.Cos(Time.unscaledTime / 1.2f * Mathf.PI * 2f));
                halo.localScale = new Vector3(s, s, 1);
            }
        }
    }

    /// <summary>Reports press and release (inside or not) on its object.</summary>
    public sealed class PressRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public System.Action Down;
        public System.Action<bool> Up;

        public void OnPointerDown(PointerEventData e) => Down?.Invoke();

        public void OnPointerUp(PointerEventData e)
        {
            var inside = RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, e.position, e.pressEventCamera);
            Up?.Invoke(inside);
        }
    }
}
