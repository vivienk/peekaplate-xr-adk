using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>Portrait phones: a full-screen night-ink card asking to turn the phone sideways.</summary>
    public sealed class RotatePromptView : MonoBehaviour
    {
        IMarketHost host;
        RectTransform root, frame;

        public void Build(IMarketHost host, RectTransform root)
        {
            this.host = host;
            this.root = root;
            var bg = Ui.Solid(root, Palette.Night, "Night");
            bg.rectTransform.Fill();
            bg.raycastTarget = true;

            // Built at the mockup's 1080×1920 portrait size, then scaled to fit the screen.
            frame = Ui.Rect("Frame", root);
            frame.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080, 1920));

            var panelImg = Ui.Sliced(frame, "panels/panel_cloth", "Panel");
            var panel = panelImg.rectTransform;
            panel.anchorMin = new Vector2(0, 1);
            panel.anchorMax = new Vector2(1, 1);
            panel.pivot = new Vector2(0.5f, 1);
            panel.offsetMin = new Vector2(96, 0);
            panel.offsetMax = new Vector2(-96, 0);
            panel.anchoredPosition = new Vector2(0, -600);
            var v = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(72, 72, 88, 96);
            v.spacing = 48;
            v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Phone outline turned sideways: 192×320 with a 16-unit ink border, rotated −90°.
            var phoneBox = Ui.Rect("PhoneBox", panel);
            Ui.Size(phoneBox, -1, 320 + 96);
            var phone = Ui.Solid(phoneBox, Palette.Ink, "Phone").rectTransform;
            phone.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(192, 320));
            phone.localEulerAngles = new Vector3(0, 0, -90);
            Ui.Solid(phone, Palette.Navy, "Screen").rectTransform.Fill(16, 16, 16, 16);

            Ui.Text(panel, "Turn your phone sideways", true, 96, Palette.Ink, TextAlignmentOptions.Center, 88, "H1");
            Ui.Text(panel, "The market opens in landscape.", false, 52, Palette.Ink, TextAlignmentOptions.Center, 60, "Body");
            root.gameObject.SetActive(false);
        }

        public void SetVisible(bool on)
        {
            if (root == null) return;
            if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on);
            if (on) Fit();
        }

        void Fit()
        {
            var m = host.Metrics;
            var s = Mathf.Min(m.W / 1080f, m.H / 1920f);
            frame.localScale = new Vector3(s, s, 1);
        }

        void Update()
        {
            if (root != null && root.gameObject.activeInHierarchy) Fit();
        }
    }
}
