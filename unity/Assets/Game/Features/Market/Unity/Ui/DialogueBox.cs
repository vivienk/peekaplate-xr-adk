using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    public enum DialogueSkin { Person, Cat, Holo }

    /// <summary>Bottom dialogue box: nameplate flap, portrait, typewriter text at 40 chars/s, and a continue cue.</summary>
    public sealed class DialogueBox : MonoBehaviour, IPointerClickHandler
    {
        IMarketHost host;
        RectTransform root, box, namePlate, nextRow, keyCap;
        Image panel, flap, portraitPlate, portrait, holoIcon;
        TextMeshProUGUI nameText, body, nextText;
        Image chevron;
        string[] lines;
        int line;
        float typed;
        int lastBlip;
        string voice;
        DialogueSkin skin;
        public System.Action Finished;
        public System.Action<bool> TalkingChanged;
        public bool IsOpen { get; private set; }

        public void Build(IMarketHost h, RectTransform parent)
        {
            host = h;
            root = Ui.Rect("Dialogue", parent).Fill();
            var catcher = root.gameObject.AddComponent<Image>();
            catcher.color = Color.clear;
            catcher.raycastTarget = true;

            panel = Ui.Sliced(root, "panels/panel_cloth", "Box");
            box = panel.rectTransform;
            box.anchorMin = box.anchorMax = new Vector2(0, 0);
            box.pivot = new Vector2(0.5f, 0);

            flap = Ui.Sliced(box, "panels/flap_red", "NamePlate");
            namePlate = flap.rectTransform;
            namePlate.anchorMin = namePlate.anchorMax = new Vector2(0, 1);
            namePlate.pivot = new Vector2(0, 1);
            var nrow = Ui.Row(namePlate, 0, TextAnchor.MiddleCenter);
            nrow.padding = new RectOffset(48, 48, 16, 32);
            nameText = Ui.Text(namePlate, "", true, 64, Palette.Cream, TextAlignmentOptions.Center, 64);
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            var fit = namePlate.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            portraitPlate = Ui.Solid(box, Palette.CreamShade, "Portrait");
            portraitPlate.rectTransform.TopLeft(48, 40, 192, 216);
            portrait = Ui.Image(portraitPlate.rectTransform, null, "Sprite");
            portrait.rectTransform.anchorMin = portrait.rectTransform.anchorMax = new Vector2(0.5f, 0);
            portrait.rectTransform.pivot = new Vector2(0.5f, 0);
            portrait.rectTransform.anchoredPosition = new Vector2(0, 12);
            holoIcon = Ui.Icon(portraitPlate.rectTransform, "holo", Palette.Cyan, 144);
            holoIcon.rectTransform.At(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 36), new Vector2(144, 144));

            body = Ui.Text(box, "", false, 52, Palette.Ink, TextAlignmentOptions.TopLeft, 60, "Line");
            body.rectTransform.anchorMin = new Vector2(0, 0);
            body.rectTransform.anchorMax = new Vector2(1, 1);
            body.rectTransform.offsetMin = new Vector2(48 + 192 + 32, 80);
            body.rectTransform.offsetMax = new Vector2(-48, -48);

            nextRow = Ui.Rect("Next", box);
            nextRow.At(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-56, 40), new Vector2(400, 80));
            var row = Ui.Row(nextRow, 12, TextAnchor.MiddleRight);
            keyCap = Ui.KeyCap(nextRow, "E");
            nextText = Ui.Text(nextRow, "Next", false, 48, Palette.Ink, TextAlignmentOptions.Right, 60);
            nextText.textWrappingMode = TextWrappingModes.NoWrap;
            chevron = Ui.Icon(nextRow, "chev_right", Palette.Ink);
            Ui.Size(chevron, 48, 48);
            root.gameObject.SetActive(false);
        }

        public void Open(string speaker, string[] text, DialogueSkin s, Sprite portraitSprite, float portraitScale, string blipVoice)
        {
            skin = s;
            lines = text;
            line = 0;
            typed = 0;
            lastBlip = 0;
            voice = blipVoice;
            nameText.text = speaker;
            var holo = s == DialogueSkin.Holo;
            Ui.Skin(panel, host.Art.Ui(holo ? "panels/panel_holo" : "panels/panel_cloth"));
            flap.sprite = host.Art.Ui(holo ? "panels/flap_teal" : s == DialogueSkin.Cat ? "panels/flap_plum" : "panels/flap_red");
            nameText.color = s == DialogueSkin.Person ? Palette.Ink : Palette.Cream; // ink on the orange flap
            portraitPlate.color = holo ? Palette.HoloFill : Palette.CreamShade;
            portrait.enabled = portraitSprite != null && !holo;
            holoIcon.enabled = holo;
            if (portraitSprite != null)
            {
                portrait.sprite = portraitSprite;
                portrait.rectTransform.sizeDelta = portraitSprite.rect.size * portraitScale;
            }
            body.font = holo ? host.Art.Display : host.Art.Body;
            body.fontSize = holo ? 64 : 52;
            body.color = holo ? Palette.HoloText : Palette.Ink;
            Ui.SetLineHeight(body, holo ? 64 : 60);
            nextText.color = holo ? Palette.Hex(0x9ff6ff) : Palette.Ink;
            chevron.color = nextText.color;
            IsOpen = true;
            root.gameObject.SetActive(true);
            Relayout();
            ShowLine();
            var g = Ui.GetOrAdd<CanvasGroup>(root);
            Tween.Run(this, "fade", 0.12f, t => g.alpha = t);
        }

        public void Relayout()
        {
            var m = host.Metrics;
            var w = Mathf.Min(1440, m.SafeWidth - (host.TouchMode ? 480 : 0));
            box.sizeDelta = new Vector2(w, 296);
            box.anchoredPosition = new Vector2(m.SafeCenterX, m.SafeB);
            namePlate.anchoredPosition = new Vector2(46, 64);
        }

        void ShowLine()
        {
            body.text = lines[line];
            body.maxVisibleCharacters = 0;
            typed = 0;
            lastBlip = 0;
            TalkingChanged?.Invoke(true);
        }

        bool Typing => typed < lines[line].Length;

        /// <summary>E/Space/Enter/tap: completes the typing first, then advances or finishes.</summary>
        public void Advance()
        {
            if (!IsOpen) return;
            if (Typing)
            {
                typed = lines[line].Length;
                body.maxVisibleCharacters = 9999;
                TalkingChanged?.Invoke(false);
                return;
            }
            if (line + 1 < lines.Length)
            {
                line++;
                ShowLine();
                return;
            }
            Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            TalkingChanged?.Invoke(false);
            var g = root.GetComponent<CanvasGroup>();
            Tween.Run(this, "fade", 0.1f, t => g.alpha = 1 - t, () => root.gameObject.SetActive(false));
            Finished?.Invoke();
        }

        public void OnPointerClick(PointerEventData e) => Advance();

        public void Tick(float dt)
        {
            if (!IsOpen) return;
            var touch = host.TouchMode;
            var keys = !touch && !host.HeadsetPointer;
            if (keyCap.gameObject.activeSelf != keys) keyCap.gameObject.SetActive(keys);
            var next = touch ? "Tap to continue" : keys ? "Next" : host.InVr ? "Trigger or A to continue" : "Click to continue";
            if (nextText.text != next) nextText.text = next;
            if (!Typing) return;
            typed = Mathf.Min(lines[line].Length, typed + 40f * dt);
            var n = (int)typed;
            body.maxVisibleCharacters = n;
            // A blip every 3 characters (spaces skipped).
            var count = 0;
            for (var i = 0; i < n; i++) if (lines[line][i] != ' ') count++;
            if (count / 3 > lastBlip)
            {
                lastBlip = count / 3;
                if (voice != null) host.Audio.Play("sfx-talk-blip", 1f, 0f, true, voice);
            }
            if (!Typing) TalkingChanged?.Invoke(false);
        }

        void Awake()
        {
            // The click handler lives on the full-screen catcher so a tap anywhere advances.
        }

        public void HookClicks()
        {
            var relay = root.gameObject.AddComponent<ClickRelay>();
            relay.Clicked = Advance;
        }
    }

    /// <summary>Forwards a uGUI click on its object to a callback.</summary>
    public sealed class ClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public System.Action Clicked;
        public void OnPointerClick(PointerEventData e) => Clicked?.Invoke();
    }
}
