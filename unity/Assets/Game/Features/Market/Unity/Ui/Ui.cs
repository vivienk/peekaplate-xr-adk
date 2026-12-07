using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Market.Unity
{
    /// <summary>Builders for the noren UI in canvas units (1/1080 of the screen height). Positions use the mockups' top-left convention.</summary>
    public static class Ui
    {
        public static MarketArt Art;

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Stretches to fill the parent with insets (left, top, right, bottom).</summary>
        public static RectTransform Fill(this RectTransform rt, float l = 0, float t = 0, float r = 0, float b = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            return rt;
        }

        /// <summary>Places a box by its top-left corner relative to the parent's top-left, y down (mockup coordinates).</summary>
        public static RectTransform TopLeft(this RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>Places a box by anchor (0..1 of the parent) and pivot, with an offset in units (y up).</summary>
        public static RectTransform At(this RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Image(Transform parent, Sprite sprite, string name = "Image", bool sliced = false)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            if (sliced) Skin(img, sprite);
            return img;
        }

        /// <summary>Sets a nine-sliced part; the paper slip tiles so its torn edge repeats instead of stretching.</summary>
        public static void Skin(Image img, Sprite sprite)
        {
            img.sprite = sprite;
            img.type = sprite != null && sprite.name == "panel_cloth" ? UnityEngine.UI.Image.Type.Tiled : UnityEngine.UI.Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.fillCenter = true;
        }

        public static Image Solid(Transform parent, Color c, string name = "Solid")
        {
            var img = Image(parent, null, name);
            img.color = c;
            return img;
        }

        public static Image Sliced(Transform parent, string part, string name = null) => Image(parent, Art.Ui(part), name ?? part, true);

        public static Image Icon(Transform parent, string icon, Color tint, float size = 48)
        {
            var img = Image(parent, Art.Icon(icon), "icon_" + icon);
            img.color = tint;
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, bool display, float size, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left, float lineHeight = 0, string name = "Text")
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = display ? Art.Display : Art.Body;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.extraPadding = true;
            SetLineHeight(t, lineHeight > 0 ? lineHeight : size * 1.15f);
            return t;
        }

        /// <summary>Spaces lines to a CSS line height: lineSpacing = (lineHeight / size − d) × 100.</summary>
        public static void SetLineHeight(TMP_Text t, float lineHeight)
        {
            var face = t.font.faceInfo;
            var d = face.lineHeight / face.pointSize;
            t.lineSpacing = (lineHeight / t.fontSize - d) * 100f;
        }

        public static void Outline(TMP_Text t) => t.fontSharedMaterial = t.font == Art.Display ? Art.DisplayOutline : Art.BodyOutline;

        /// <summary>A horizontal row that lays children left to right with a gap and centres them vertically.</summary>
        public static HorizontalLayoutGroup Row(RectTransform rt, float gap, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = gap;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        public static LayoutElement Size(Component c, float w, float h)
        {
            var le = Ui.GetOrAdd<LayoutElement>(c.gameObject);
            if (w >= 0) { le.minWidth = w; le.preferredWidth = w; }
            if (h >= 0) { le.minHeight = h; le.preferredHeight = h; }
            return le;
        }

        /// <summary>A key cap with a live letter (Jersey 10, 64), at least 72×80.</summary>
        public static RectTransform KeyCap(Transform parent, string label)
        {
            var img = Sliced(parent, "prompts/keycap", "Key " + label);
            var rt = img.rectTransform;
            var hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(20, 20, 4, 16);
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            var t = Text(rt, label, true, 64, Palette.Ink, TextAlignmentOptions.Center, 48);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var fit = rt.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = 72;
            le.minHeight = 80;
            le.preferredHeight = 80;
            rt.sizeDelta = new Vector2(72, 80);
            return rt;
        }

        /// <summary>An arrow key cap: the chevron icon turned to the direction (the fonts have no arrows).</summary>
        public static RectTransform ArrowCap(Transform parent, float degrees)
        {
            var img = Sliced(parent, "prompts/keycap", "Arrow");
            var rt = img.rectTransform;
            rt.sizeDelta = new Vector2(80, 80);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = 80;
            le.minHeight = le.preferredHeight = 80;
            var icon = Icon(rt, "chev_right", Palette.Ink, 40);
            icon.rectTransform.At(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 4), new Vector2(40, 40));
            icon.rectTransform.localEulerAngles = new Vector3(0, 0, degrees);
            return rt;
        }

        /// <summary>
        /// The 4-unit ink outline of the orange hearts and chili icons: three Outline components (effect distance (4,4), (4,0), (0,4))
        /// cover the 8 neighbours of one glyph pixel, since the icon PNGs are plain white silhouettes.
        /// </summary>
        public static Image InkOutline(Image img)
        {
            foreach (var d in new[] { new Vector2(4, 0), new Vector2(0, 4) })
            {
                var o = img.gameObject.AddComponent<Outline>();
                o.effectColor = Palette.Ink;
                o.effectDistance = d;
                o.useGraphicAlpha = true;
            }
            // The outline eats 4 units of the gap to a label beside it; a spacer gives the gap back.
            var parent = img.transform.parent;
            if (parent != null && parent.GetComponent<HorizontalLayoutGroup>() != null)
            {
                var gap = Rect("OutlineGap", parent);
                gap.SetSiblingIndex(img.transform.GetSiblingIndex() + 1);
                Size(gap, 4, 1);
            }
            return img;
        }

        /// <summary>An orange heart (or chili) icon with its ink outline.</summary>
        public static Image OrangeIcon(Transform parent, string icon, float size = 48) => InkOutline(Icon(parent, icon, Palette.Red, size));

        /// <summary>GetComponent or AddComponent (Unity's fake null defeats <c>??</c>).</summary>
        public static T GetOrAdd<T>(Component c) where T : Component
        {
            var x = c.GetComponent<T>();
            return x != null ? x : c.gameObject.AddComponent<T>();
        }

        public static T GetOrAdd<T>(GameObject g) where T : Component
        {
            var x = g.GetComponent<T>();
            return x != null ? x : g.AddComponent<T>();
        }

        public static void SetActive(Component c, bool on)
        {
            if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
        }

        public static void Clear(Transform t)
        {
            for (var i = t.childCount - 1; i >= 0; i--) Object.Destroy(t.GetChild(i).gameObject);
        }
    }
}
