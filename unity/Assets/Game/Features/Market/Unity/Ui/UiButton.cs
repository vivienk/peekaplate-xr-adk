using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    public enum ButtonSkin { Normal, Primary, Row, Plain }

    /// <summary>A cloth-tab button: normal, hover (desktop only), pressed, keyboard focus and disabled states, per the GDD's component table.</summary>
    public sealed class UiButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform Rect { get; private set; }
        /// <summary>The visible body; content goes under <see cref="Content"/>.</summary>
        public Image Body { get; private set; }
        public RectTransform Content { get; private set; }
        public TextMeshProUGUI Label { get; private set; }
        public TextMeshProUGUI Value { get; private set; }
        public Image IconImage { get; private set; }
        public Action OnClick;
        public bool Interactable = true;
        public bool Focusable = true;

        ButtonSkin skin;
        Image ring;
        bool hover, pressed, focused;
        static Sprite normal, hoverS, pressedS, disabled, primary, primaryHover, primaryPressed, row;

        public static UiButton Create(Transform parent, string name, ButtonSkin skin = ButtonSkin.Normal)
        {
            var rt = Ui.Rect(name, parent);
            var b = rt.gameObject.AddComponent<UiButton>();
            b.Init(skin);
            return b;
        }

        void Init(ButtonSkin s)
        {
            skin = s;
            if (normal == null)
            {
                normal = Ui.Art.Ui("buttons/btn_normal");
                hoverS = Ui.Art.Ui("buttons/btn_hover");
                pressedS = Ui.Art.Ui("buttons/btn_pressed");
                disabled = Ui.Art.Ui("buttons/btn_disabled");
                primary = Ui.Art.Ui("buttons/btn_primary");
                primaryHover = Ui.Art.Ui("buttons/btn_primary_hover");
                primaryPressed = Ui.Art.Ui("buttons/btn_primary_pressed");
                row = Ui.Art.Ui("panels/panel_cloth");
            }
            Rect = (RectTransform)transform;
            var hit = gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;

            ring = Ui.Sliced(Rect, "buttons/focus_ring", "FocusRing");
            ring.rectTransform.Fill(-20, -20, -20, -24); // clear of the control; tight grids and scroll lists leave no room for more
            ring.gameObject.SetActive(false);

            Body = Ui.Image(Rect, null, "Body", true);
            Body.rectTransform.Fill();
            var pivotTop = new GameObject("Content", typeof(RectTransform));
            Content = (RectTransform)pivotTop.transform;
            Content.SetParent(Body.rectTransform, false);
            Content.Fill(16, 20, 16, 24);
            if (skin == ButtonSkin.Plain) Body.enabled = false;
            Body.rectTransform.pivot = new Vector2(0.5f, 1f);
            Refresh();
        }

        /// <summary>Lays out an optional icon and label (and a right-aligned value) centred in the button.</summary>
        public UiButton WithLabel(string text, string icon = null, Color? iconTint = null, float size = 48, bool display = false)
        {
            var row = Ui.Row(Content, 16, TextAnchor.MiddleCenter);
            row.padding = new RectOffset(0, 0, 0, 0);
            var textColor = Palette.Ink; // ink on cream and on the orange primary (cream on orange fails contrast)
            if (icon != null)
            {
                IconImage = Ui.Icon(Content, icon, iconTint ?? textColor);
                Ui.Size(IconImage, 48, 48);
            }
            if (text != null)
            {
                Label = Ui.Text(Content, text, display, size, textColor, TextAlignmentOptions.Center, 60);
                Label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            return this;
        }

        /// <summary>Adds a live value right-aligned in ink-soft (toggles, counters).</summary>
        public UiButton WithValue(string value)
        {
            var row = Content.GetComponent<HorizontalLayoutGroup>();
            if (row != null) { row.childAlignment = TextAnchor.MiddleLeft; row.padding = new RectOffset(28, 28, 0, 0); }
            var spacer = Ui.Rect("Spacer", Content);
            var le = spacer.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1;
            Value = Ui.Text(Content, value, false, 48, Palette.InkSoft, TextAlignmentOptions.Right, 60, "Value");
            Value.textWrappingMode = TextWrappingModes.NoWrap;
            return this;
        }

        public void SetSkin(ButtonSkin s)
        {
            skin = s;
            var c = Palette.Ink;
            if (Label != null) Label.color = c;
            Refresh();
        }

        public void SetFocused(bool on)
        {
            focused = on;
            Refresh();
        }

        public void SetInteractable(bool on)
        {
            Interactable = on;
            Refresh();
        }

        void Refresh()
        {
            if (Body == null) return;
            Sprite s;
            if (skin == ButtonSkin.Row) s = row;
            else if (!Interactable) s = disabled;
            else if (skin == ButtonSkin.Primary) s = pressed ? primaryPressed : hover ? primaryHover : primary;
            else s = pressed ? pressedS : hover ? hoverS : normal;
            Ui.Skin(Body, s);
            ring.gameObject.SetActive(focused && Interactable);
            var lift = skin == ButtonSkin.Row ? 8f : 4f;
            var y = pressed ? -4f : hover ? lift : 0f;
            Body.rectTransform.anchoredPosition = new Vector2(0, y);
            Body.rectTransform.offsetMin = new Vector2(0, y);
            Body.rectTransform.offsetMax = new Vector2(0, y);
        }

        static bool IsMouse(PointerEventData e) =>
            !(e is ExtendedPointerEventData x) || x.pointerType == UIPointerType.MouseOrPen;

        public void OnPointerEnter(PointerEventData e)
        {
            if (!IsMouse(e) || !Interactable) return;
            hover = true;
            Refresh();
            if (UiSettings.ReducedMotion) return;
            var rowSkin = skin == ButtonSkin.Row;
            Tween.Run(this, "sway", rowSkin ? 0.16f : 0.36f, t =>
            {
                float a;
                if (rowSkin) a = -0.6f * Tween.EaseOut(t);
                else a = t < 0.33f ? Mathf.Lerp(0, -1.5f, t / 0.33f) : t < 0.66f ? Mathf.Lerp(-1.5f, 1f, (t - 0.33f) / 0.33f) : Mathf.Lerp(1f, 0f, (t - 0.66f) / 0.34f);
                if (Body != null) Body.rectTransform.localEulerAngles = new Vector3(0, 0, a);
            });
        }

        public void OnPointerExit(PointerEventData e)
        {
            hover = false;
            pressed = false;
            Tween.Stop(this, "sway");
            if (Body != null) Body.rectTransform.localEulerAngles = Vector3.zero;
            Refresh();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!Interactable) return;
            pressed = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData e)
        {
            pressed = false;
            Refresh();
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (!Interactable || e.button != PointerEventData.InputButton.Left) return;
            UiSettings.LastPointerWasTouch = !IsMouse(e);
            OnClick?.Invoke();
        }

        /// <summary>Plays the pressed look briefly, for keyboard activation.</summary>
        public void Press()
        {
            if (!Interactable) return;
            pressed = true;
            Refresh();
            Tween.Run(this, "press", 0.06f, _ => { }, () => { pressed = false; Refresh(); });
            OnClick?.Invoke();
        }
    }

    /// <summary>Session-wide UI flags the shared widgets read (owned and set by the market director).</summary>
    public static class UiSettings
    {
        public static bool ReducedMotion;
        public static bool LastPointerWasTouch;
    }
}
