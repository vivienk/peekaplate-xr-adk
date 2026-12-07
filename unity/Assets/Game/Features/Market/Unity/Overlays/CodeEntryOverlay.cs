using System.Collections.Generic;
using Game.Market.Logic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>
    /// Code entry over the title: 18 slots, an on-screen keypad (32 symbols, Delete, Continue) and typing on a physical keyboard.
    /// The director forwards only Esc here (Back → title); this overlay reads every other key itself, so typed letters such as
    /// E, M, P, Q, R and V go into the slots instead of acting as game keys.
    /// </summary>
    public sealed class CodeEntryOverlay : Overlay
    {
        const int Length = 18;
        const string HintKeys = "Type your 18 characters, or use the keys.";
        const string HintTouch = "Tap the keys to enter your 18 characters.";
        const string HintPointer = "Click the keys to enter your 18 characters.";
        const string ErrorText = "That code doesn't match. Check each character and try again.";

        string Hint => touch ? HintTouch : Host.HeadsetPointer ? HintPointer : HintKeys;

        readonly List<char> chars = new List<char>();
        readonly Image[] slots = new Image[Length];
        readonly TextMeshProUGUI[] slotText = new TextMeshProUGUI[Length];
        readonly TextMeshProUGUI[] dashes = new TextMeshProUGUI[2];
        readonly UiButton[] keys = new UiButton[MarketCodes.Alphabet.Length];
        readonly List<(KeyControl key, char c)> typing = new List<(KeyControl, char)>();
        Keyboard typingFor;
        Sprite slotNormal, slotActive, slotError;
        RectTransform slotsRoot, keypad;
        TextMeshProUGUI label, message, sub;
        UiButton back, deleteKey, continueButton;
        int cursor;
        bool error, narrow, touch;
        float openedAt;
        Vector2 slotsBase;

        protected override float ScrimAlpha => 0.94f;

        protected override void Build()
        {
            BuildFrame("cream", null, closeButton: false);
            var h = HeaderTitle(Art.Icon("code"), 96, "Continue with code", "Enter it to restore your market", Palette.Ink, 184, Palette.Ink);
            sub = h.sub;

            back = UiButton.Create(Panel, "Back");
            back.Rect.At(new Vector2(0, 1), new Vector2(0, 1), new Vector2(48, -48), new Vector2(132, 132));
            back.WithLabel(null, "back");
            back.OnClick = () => { Host.Audio.Ui("sfx-ui-back"); Host.CloseTop(); };

            slotNormal = Art.Ui("prompts/code_slot");
            slotActive = Art.Ui("prompts/code_slot_active");
            slotError = Art.Ui("prompts/code_slot_error");

            label = Ui.Text(Panel, "Your Market code", false, 52, Palette.Ink, TextAlignmentOptions.Left, 60, "Label");
            slotsRoot = Ui.Rect("Slots", Panel);
            for (var i = 0; i < Length; i++)
            {
                var img = Ui.Image(slotsRoot, slotNormal, "Slot" + i, true);
                img.raycastTarget = true;
                var index = i;
                img.gameObject.AddComponent<SlotPress>().Pressed = () => MoveCursor(index);
                slots[i] = img;
                var t = Ui.Text(img.rectTransform, "", true, 72, Palette.Ink, TextAlignmentOptions.Center, 64, "Char");
                t.rectTransform.Fill(0, 0, 0, 8);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                slotText[i] = t;
            }
            for (var i = 0; i < 2; i++)
            {
                dashes[i] = Ui.Text(slotsRoot, "-", true, 72, Palette.Ink, TextAlignmentOptions.Center, 64, "Dash");
                dashes[i].textWrappingMode = TextWrappingModes.NoWrap;
            }
            message = Ui.Text(Panel, HintKeys, false, 48, Palette.InkSoft, TextAlignmentOptions.TopLeft, 52, "Message");

            continueButton = UiButton.Create(Panel, "Continue");
            continueButton.WithLabel("Continue", "chev_right");
            continueButton.OnClick = SubmitCode;

            keypad = Ui.Rect("Keypad", Panel);
            for (var i = 0; i < keys.Length; i++)
            {
                var c = MarketCodes.Alphabet[i];
                var k = UiButton.Create(keypad, "Key " + c);
                k.WithLabel(c.ToString(), null, null, 64, true);
                k.OnClick = () => Type(c);
                keys[i] = k;
            }
            deleteKey = UiButton.Create(keypad, "Delete");
            deleteKey.WithLabel("Delete", "delete");
            deleteKey.OnClick = Delete;

            Header.SetAsLastSibling();
            back.transform.SetAsLastSibling();
        }

        public override void OnOpen()
        {
            chars.Clear();
            cursor = 0;
            error = false;
            openedAt = Time.unscaledTime;
            touch = Host.TouchMode;
            Focus.ShowRing = !touch;
            Refresh();
            Focus.Clear();
            Focus.Add(back);
            Focus.Add(continueButton);
            foreach (var k in keys) Focus.Add(k);
            Focus.Add(deleteKey);
            Focus.Set(keys[0]);
        }

        public override void Relayout()
        {
            var m = Host.Metrics;
            touch = Host.TouchMode;
            // Narrow (4:3): a wider main flap (13:1:1, as ui-code-entry-4x3 measures) so the header copy fits.
            if (Flaps != null && Flaps.Length == 3)
            {
                Flaps[0].GetComponent<LayoutElement>().flexibleWidth = m.Narrow ? 13 : 6;
                for (var i = 0; i < 3; i++)
                {
                    var le = Flaps[i].GetComponent<LayoutElement>();
                    le.preferredWidth = m.Narrow ? 0 : i == 0 ? 96 : 48;
                    le.minWidth = 0;
                }
            }
            // Phones: nothing under the home bar.
            PanelHeight = m.Touch ? Mathf.Min(968, 1080 - 56 - m.SafeB) : 968;
            base.Relayout();
            narrow = m.Narrow;
            var w = m.PanelWidth(PanelCap);
            if (narrow) LayoutNarrow(w);
            else LayoutWide(w);
            slotsBase = slotsRoot.anchoredPosition;
            sub.text = narrow ? Hint : "Enter it to restore your market";
            Refresh();
        }

        void LayoutWide(float w)
        {
            label.gameObject.SetActive(!touch);
            label.rectTransform.TopLeft(72, 228, 516, 60);
            var slotsTop = touch ? 216f : 296f;
            var rowGap = touch ? 12f : 24f;
            slotsRoot.TopLeft(72, slotsTop, 6 * 72 + 5 * 8, 3 * 96 + 2 * rowGap);
            for (var i = 0; i < Length; i++)
                slots[i].rectTransform.TopLeft((i % 6) * 80, (i / 6) * (96 + rowGap), 72, 96);
            foreach (var d in dashes) d.gameObject.SetActive(false);
            var msgTop = slotsTop + 3 * 96 + 2 * rowGap + 12;
            message.alignment = TextAlignmentOptions.TopLeft;
            message.rectTransform.TopLeft(72, msgTop, 516, 160);
            continueButton.transform.SetParent(Panel, false);
            continueButton.Rect.TopLeft(72, touch ? 736 : 808, 516, 132);

            const float keypadW = 7 * 132 + 6 * 16;
            keypad.TopLeft(w - 72 - keypadW, touch ? 212 : 224, keypadW, 5 * 132 + 4 * 16);
            for (var i = 0; i < keys.Length; i++)
                keys[i].Rect.TopLeft((i % 7) * 148, (i / 7) * 148, 132, 132);
            deleteKey.Rect.TopLeft(4 * 148, 4 * 148, 3 * 132 + 2 * 16, 132);
        }

        void LayoutNarrow(float w)
        {
            label.gameObject.SetActive(false);
            const float slot = 56, gap = 6, sep = 24, dashW = 24;
            const float group = 6 * slot + 5 * gap;
            var total = 3 * group + 2 * (sep * 2 + dashW);
            slotsRoot.TopLeft((w - total) * 0.5f, 216, total, 80);
            for (var i = 0; i < Length; i++)
            {
                var g = i / 6;
                var x = g * (group + 2 * sep + dashW) + (i % 6) * (slot + gap);
                slots[i].rectTransform.TopLeft(x, 0, slot, 80);
            }
            for (var i = 0; i < 2; i++)
            {
                dashes[i].gameObject.SetActive(true);
                dashes[i].rectTransform.TopLeft((i + 1) * group + i * (2 * sep + dashW) + sep, 0, dashW, 80);
            }
            message.alignment = TextAlignmentOptions.Top;
            message.rectTransform.TopLeft(48, 308, w - 96, 60);

            const float keypadW = 9 * 132 + 8 * 8;
            keypad.TopLeft((w - keypadW) * 0.5f, 384, keypadW, 4 * 132 + 3 * 8);
            for (var i = 0; i < keys.Length; i++)
                keys[i].Rect.TopLeft((i % 9) * 140, (i / 9) * 140, 132, 132);
            deleteKey.Rect.TopLeft(5 * 140, 3 * 140, 2 * 132 + 8, 132);
            continueButton.transform.SetParent(keypad, false);
            continueButton.Rect.TopLeft(7 * 140, 3 * 140, 2 * 132 + 8, 132);
        }

        // ---------- entry ----------

        void Type(char raw)
        {
            var c = MarketCodes.NormaliseChar(raw);
            if (c == '\0' || c == '?') return;
            if (error) ClearError();
            if (cursor >= Length) return; // a 19th character is ignored
            if (cursor < chars.Count) chars[cursor] = c;
            else chars.Add(c);
            cursor++;
            Host.Audio.Ui("sfx-code-key");
            Refresh();
        }

        void Delete()
        {
            if (error) ClearError();
            if (cursor <= 0) return;
            chars.RemoveAt(cursor - 1);
            cursor--;
            Host.Audio.Ui("sfx-code-key");
            Refresh();
        }

        void MoveCursor(int index)
        {
            cursor = Mathf.Min(index, chars.Count);
            Host.Audio.Ui("sfx-ui-move");
            Refresh();
        }

        void SubmitCode()
        {
            if (chars.Count < Length) return;
            if (Host.SubmitMarketCode(new string(chars.ToArray()))) return;
            error = true;
            Host.Audio.Ui("sfx-code-bad");
            Refresh();
            if (Host.Options.ReducedMotion) return;
            Tween.Run(slotsRoot, "shake", 0.3f, t =>
                    slotsRoot.anchoredPosition = slotsBase + new Vector2(12f * Mathf.Sin(t * Mathf.PI * 6f) * (1f - t), 0),
                () => slotsRoot.anchoredPosition = slotsBase);
        }

        void ClearError()
        {
            error = false;
            Refresh();
        }

        void Refresh()
        {
            for (var i = 0; i < Length; i++)
            {
                slotText[i].text = i < chars.Count ? chars[i].ToString() : "";
                slots[i].sprite = error ? slotError : i == cursor ? slotActive : slotNormal;
                slotText[i].fontSize = narrow ? 64 : 72;
            }
            message.text = error ? ErrorText : narrow ? "" : Hint;
            message.color = error ? Palette.OrangeDeep : Palette.InkSoft;
            var ready = chars.Count == Length;
            continueButton.SetInteractable(ready);
            continueButton.SetSkin(ready ? ButtonSkin.Primary : ButtonSkin.Normal);
            var faded = ready ? Palette.Ink : Palette.Disabled;
            continueButton.Label.color = faded;
            continueButton.IconImage.color = faded;
        }

        // ---------- keys ----------

        public override void Tick(float dt)
        {
            if (Host.TouchMode != touch) Relayout();
            var kb = Keyboard.current;
            if (kb == null || Time.unscaledTime - openedAt < 0.15f) return; // the press that opened this is not typed
            if (typingFor != kb) BindKeys(kb);
            foreach (var (key, c) in typing)
                if (key != null && key.wasPressedThisFrame) Type(c);
            if (kb.backspaceKey.wasPressedThisFrame) Delete();
            // Enter submits once all 18 are in; before that it presses the focused key, so keyboard-only players can use the keypad.
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                if (chars.Count == Length) SubmitCode();
                else Focus.Submit();
            }
            // Arrows move the keypad focus; WASD are letters here.
            var dir = kb.leftArrowKey.wasPressedThisFrame ? Vector2Int.left : kb.rightArrowKey.wasPressedThisFrame ? Vector2Int.right
                : kb.upArrowKey.wasPressedThisFrame ? Vector2Int.up : kb.downArrowKey.wasPressedThisFrame ? Vector2Int.down : Vector2Int.zero;
            if (dir != Vector2Int.zero && Focus.Move(dir)) Host.Audio.Ui("sfx-ui-move");
        }

        void BindKeys(Keyboard kb)
        {
            typingFor = kb;
            typing.Clear();
            for (var c = 'A'; c <= 'Z'; c++) typing.Add((kb[(Key)System.Enum.Parse(typeof(Key), c.ToString())], c));
            for (var d = 0; d <= 9; d++)
            {
                var c = (char)('0' + d);
                typing.Add((kb[(Key)System.Enum.Parse(typeof(Key), "Digit" + d)], c));
                typing.Add((kb[(Key)System.Enum.Parse(typeof(Key), "Numpad" + d)], c));
            }
        }

        // The director routes no keys here but Esc; these keep a stray call from acting twice.
        public override void Navigate(Vector2Int dir) { }

        public override void Submit() { }

        /// <summary>Esc returns to the title.</summary>
        public override bool Back() => false;

        sealed class SlotPress : MonoBehaviour, IPointerClickHandler
        {
            public System.Action Pressed;
            public void OnPointerClick(PointerEventData e) => Pressed?.Invoke();
        }
    }
}
